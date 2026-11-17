using Altius.Api.Application.Common;
using Altius.Api.Application.Quotes;
using Altius.Api.Domain.Quotes;
using Dapper;
using MySqlConnector;

namespace Altius.Api.Infrastructure.Data;

public sealed class MySqlQuoteRepository(MySqlConnectionFactory connectionFactory) : IQuoteRepository
{
    public async Task<QuoteView> CreateAsync(QuoteDraft draft, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var quoteId = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO quotes (quote_number) VALUES (@Number); SELECT LAST_INSERT_ID();",
            new { draft.Number }, transaction, cancellationToken: cancellationToken));

        await InsertVersionAsync(connection, transaction, quoteId, 1, draft, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await GetAsync(quoteId, 1, cancellationToken))!;
    }

    public async Task<QuoteView> CreateRevisionAsync(
        long quoteId,
        QuoteDraft draft,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var latest = await connection.QuerySingleOrDefaultAsync<VersionStatusRow>(new CommandDefinition(
            """
            SELECT version_number AS Version, status AS Status
            FROM quote_versions
            WHERE quote_id = @QuoteId
            ORDER BY version_number DESC
            LIMIT 1 FOR UPDATE
            """,
            new { QuoteId = quoteId }, transaction, cancellationToken: cancellationToken));

        if (latest is null)
        {
            throw new NotFoundException("Quote was not found.");
        }

        if (!string.Equals(latest.Status, "sent", StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException("Only a sent quote can be revised.");
        }

        var nextVersion = latest.Version + 1;
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE quote_versions SET status = 'superseded' WHERE quote_id = @QuoteId AND version_number = @Version",
            new { QuoteId = quoteId, Version = latest.Version }, transaction, cancellationToken: cancellationToken));
        await InsertHistoryAsync(
            connection,
            transaction,
            quoteId,
            latest.Version,
            "sent",
            "superseded",
            "Replaced by a new quote version.",
            cancellationToken);

        await InsertVersionAsync(connection, transaction, quoteId, nextVersion, draft, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await GetAsync(quoteId, nextVersion, cancellationToken))!;
    }

    public async Task<QuoteView?> GetAsync(long quoteId, int? version, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create();
        var header = await connection.QuerySingleOrDefaultAsync<QuoteHeaderRow>(new CommandDefinition(
            """
            SELECT q.quote_id AS Id, q.quote_number AS Number, v.version_number AS Version,
                   v.status AS Status, v.customer_name AS CustomerName, v.customer_email AS CustomerEmail,
                   v.customer_phone AS CustomerPhone, v.customer_address AS CustomerAddress,
                   v.currency AS Currency, v.valid_until AS ValidUntil, v.notes AS Notes,
                   v.subtotal AS Subtotal, v.tax_amount AS TaxAmount, v.total AS Total,
                   v.created_at AS CreatedAt, v.sent_at AS SentAt
            FROM quotes q
            INNER JOIN quote_versions v ON v.quote_id = q.quote_id
            WHERE q.quote_id = @QuoteId AND (@Version IS NULL OR v.version_number = @Version)
            ORDER BY v.version_number DESC
            LIMIT 1
            """,
            new { QuoteId = quoteId, Version = version },
            cancellationToken: cancellationToken));

        if (header is null)
        {
            return null;
        }

        var items = (await connection.QueryAsync<QuoteItemRow>(new CommandDefinition(
            """
            SELECT product_id AS ProductId, sku AS Sku, product_name AS Name,
                   description AS Description, quantity AS Quantity, unit_price AS UnitPrice,
                   tax_rate AS TaxRate, subtotal AS Subtotal, tax_amount AS TaxAmount, total AS Total,
                   item_id AS ItemId,
                   elevator_capacity_id AS ElevatorCapacityId,
                   elevator_stop_price_id AS ElevatorStopPriceId,
                   elevator_persons AS ElevatorPersons,
                   elevator_load_kg AS ElevatorLoadKg,
                   elevator_stops AS ElevatorStops,
                   elevator_travel_meters AS ElevatorTravelMeters,
                   elevator_pit_mm AS ElevatorPitMm,
                   elevator_overhead_mm AS ElevatorOverheadMm
            FROM quote_items
            WHERE quote_id = @QuoteId AND version_number = @Version
            ORDER BY item_id
            """,
            new { QuoteId = quoteId, header.Version },
            cancellationToken: cancellationToken)))
            .Select(row => new QuoteItemView(
                row.ProductId,
                row.Sku,
                row.Name,
                row.Description,
                row.Quantity,
                row.UnitPrice,
                row.TaxRate,
                row.Subtotal,
                row.TaxAmount,
                row.Total,
                row.ElevatorCapacityId,
                row.ElevatorStopPriceId,
                row.ElevatorPersons,
                row.ElevatorLoadKg,
                row.ElevatorStops,
                row.ElevatorTravelMeters,
                row.ElevatorPitMm,
                row.ElevatorOverheadMm,
                row.ItemId))
            .ToList();

        var history = await connection.QueryAsync<QuoteHistoryView>(new CommandDefinition(
            """
            SELECT from_status AS FromStatus, to_status AS ToStatus, created_at AS CreatedAt, note AS Note
            FROM quote_status_history
            WHERE quote_id = @QuoteId AND version_number = @Version
            ORDER BY history_id
            """,
            new { QuoteId = quoteId, header.Version },
            cancellationToken: cancellationToken));

        return new QuoteView(
            header.Id,
            header.Number,
            header.Version,
            Enum.Parse<QuoteStatus>(header.Status, ignoreCase: true),
            header.CustomerName,
            header.CustomerEmail,
            header.CustomerPhone,
            header.CustomerAddress,
            header.Currency,
            header.ValidUntil,
            header.Notes,
            header.Subtotal,
            header.TaxAmount,
            header.Total,
            header.CreatedAt,
            header.SentAt,
            items.AsList(),
            history.AsList());
    }

    public async Task<QuotePageView> ListAsync(
        QuoteStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > 100 ? 20 : pageSize;
        var filters = new
        {
            Status = status is null ? null : ToDatabaseStatus(status.Value),
            Search = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%"
        };

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        var totalCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            WITH latest AS (
                SELECT quote_id, MAX(version_number) AS version_number
                FROM quote_versions
                GROUP BY quote_id
            )
            SELECT COUNT(*)
            FROM quotes q
            INNER JOIN latest l ON l.quote_id = q.quote_id
            INNER JOIN quote_versions v
                ON v.quote_id = l.quote_id AND v.version_number = l.version_number
            WHERE (@Status IS NULL OR v.status = @Status)
              AND (@Search IS NULL OR q.quote_number LIKE @Search
                   OR v.customer_name LIKE @Search
                   OR v.customer_email LIKE @Search)
            """,
            filters,
            cancellationToken: cancellationToken));

        var rows = (await connection.QueryAsync<QuoteSummaryRow>(new CommandDefinition(
            """
            WITH latest AS (
                SELECT quote_id, MAX(version_number) AS version_number
                FROM quote_versions
                GROUP BY quote_id
            )
            SELECT q.quote_id AS Id, q.quote_number AS Number,
                   v.version_number AS Version, v.status AS Status,
                   v.customer_name AS CustomerName, v.customer_email AS CustomerEmail,
                   v.customer_phone AS CustomerPhone, v.total AS Total,
                   v.currency AS Currency, v.created_at AS CreatedAt, v.sent_at AS SentAt,
                   (SELECT COUNT(*) FROM quote_items i
                    WHERE i.quote_id = v.quote_id AND i.version_number = v.version_number) AS ItemCount
            FROM quotes q
            INNER JOIN latest l ON l.quote_id = q.quote_id
            INNER JOIN quote_versions v
                ON v.quote_id = l.quote_id AND v.version_number = l.version_number
            WHERE (@Status IS NULL OR v.status = @Status)
              AND (@Search IS NULL OR q.quote_number LIKE @Search
                   OR v.customer_name LIKE @Search
                   OR v.customer_email LIKE @Search)
            ORDER BY v.created_at DESC, q.quote_id DESC
            LIMIT @PageSize OFFSET @Offset
            """,
            new
            {
                filters.Status,
                filters.Search,
                PageSize = normalizedPageSize,
                Offset = (normalizedPage - 1) * normalizedPageSize
            },
            cancellationToken: cancellationToken))).ToList();

        var items = rows
            .Select(row => new QuoteSummaryView(
                row.Id,
                row.Number,
                row.Version,
                Enum.Parse<QuoteStatus>(row.Status, ignoreCase: true),
                row.CustomerName,
                row.CustomerEmail,
                row.CustomerPhone,
                row.Total,
                row.Currency,
                row.CreatedAt,
                row.SentAt,
                row.ItemCount))
            .ToList();

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)normalizedPageSize);

        return new QuotePageView(items, normalizedPage, normalizedPageSize, totalCount, totalPages);
    }

    public async Task<QuoteView?> UpdateDraftLinesAsync(
        long quoteId,
        int version,
        IReadOnlyList<UpdateQuoteLineRequest> lines,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var current = await connection.QuerySingleOrDefaultAsync<VersionStatusRow>(new CommandDefinition(
            """
            SELECT version_number AS Version, status AS Status
            FROM quote_versions
            WHERE quote_id = @QuoteId AND version_number = @Version
            FOR UPDATE
            """,
            new { QuoteId = quoteId, Version = version },
            transaction,
            cancellationToken: cancellationToken));

        if (current is null)
        {
            return null;
        }

        var currentStatus = Enum.Parse<QuoteStatus>(current.Status, ignoreCase: true);
        if (currentStatus != QuoteStatus.Draft)
        {
            throw new ConflictException("Only a draft quote can be edited.");
        }

        var items = (await connection.QueryAsync<QuoteItemRow>(new CommandDefinition(
            """
            SELECT item_id AS ItemId, product_id AS ProductId, sku AS Sku, product_name AS Name,
                   description AS Description, quantity AS Quantity, unit_price AS UnitPrice,
                   tax_rate AS TaxRate, subtotal AS Subtotal, tax_amount AS TaxAmount, total AS Total,
                   elevator_capacity_id AS ElevatorCapacityId,
                   elevator_stop_price_id AS ElevatorStopPriceId,
                   elevator_persons AS ElevatorPersons,
                   elevator_load_kg AS ElevatorLoadKg,
                   elevator_stops AS ElevatorStops,
                   elevator_travel_meters AS ElevatorTravelMeters,
                   elevator_pit_mm AS ElevatorPitMm,
                   elevator_overhead_mm AS ElevatorOverheadMm
            FROM quote_items
            WHERE quote_id = @QuoteId AND version_number = @Version
            ORDER BY item_id
            FOR UPDATE
            """,
            new { QuoteId = quoteId, Version = version },
            transaction,
            cancellationToken: cancellationToken))).ToList();

        if (items.Count == 0)
        {
            throw new NotFoundException("The quote version has no editable lines.");
        }

        var itemsById = items
            .Where(item => item.ItemId is not null)
            .ToDictionary(item => item.ItemId!.Value);

        if (lines.Count != itemsById.Count ||
            lines.Any(line => !itemsById.ContainsKey(line.ItemId)) ||
            lines.Select(line => line.ItemId).Distinct().Count() != itemsById.Count)
        {
            throw new ArgumentException(
                "Every existing quote line must be provided exactly once.");
        }

        var snapshots = new List<QuoteLineSnapshot>(lines.Count);
        foreach (var line in lines)
        {
            var item = itemsById[line.ItemId];
            var snapshot = QuoteCalculator.CalculateLine(new QuoteLineDraft(
                item.ProductId,
                item.Sku,
                item.Name,
                item.Description,
                line.Quantity,
                line.UnitPrice,
                item.TaxRate));

            snapshots.Add(snapshot);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE quote_items
                SET quantity = @Quantity, unit_price = @UnitPrice,
                    subtotal = @Subtotal, tax_amount = @TaxAmount, total = @Total
                WHERE quote_id = @QuoteId AND version_number = @Version AND item_id = @ItemId
                """,
                new
                {
                    line.Quantity,
                    line.UnitPrice,
                    snapshot.Subtotal,
                    snapshot.TaxAmount,
                    snapshot.Total,
                    QuoteId = quoteId,
                    Version = version,
                    line.ItemId
                },
                transaction,
                cancellationToken: cancellationToken));
        }

        var subtotal = snapshots.Sum(line => line.Subtotal);
        var taxAmount = snapshots.Sum(line => line.TaxAmount);
        var total = subtotal + taxAmount;

        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE quote_versions
            SET subtotal = @Subtotal, tax_amount = @TaxAmount, total = @Total
            WHERE quote_id = @QuoteId AND version_number = @Version
            """,
            new { Subtotal = subtotal, TaxAmount = taxAmount, Total = total, QuoteId = quoteId, Version = version },
            transaction,
            cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(quoteId, version, cancellationToken);
    }

    public async Task<QuoteView?> TransitionAsync(
        long quoteId,
        int version,
        QuoteStatus nextStatus,
        string? note,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var current = await connection.QuerySingleOrDefaultAsync<VersionStatusRow>(new CommandDefinition(
            """
            SELECT version_number AS Version, status AS Status
            FROM quote_versions
            WHERE quote_id = @QuoteId AND version_number = @Version
            FOR UPDATE
            """,
            new { QuoteId = quoteId, Version = version }, transaction, cancellationToken: cancellationToken));

        if (current is null)
        {
            return null;
        }

        var currentStatus = Enum.Parse<QuoteStatus>(current.Status, ignoreCase: true);
        if (!QuoteStatusTransitions.CanTransition(currentStatus, nextStatus))
        {
            throw new ConflictException($"A quote cannot transition from {currentStatus} to {nextStatus}.");
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE quote_versions
            SET status = @Status, sent_at = CASE WHEN @Status = 'sent' THEN UTC_TIMESTAMP() ELSE sent_at END
            WHERE quote_id = @QuoteId AND version_number = @Version
            """,
            new { Status = ToDatabaseStatus(nextStatus), QuoteId = quoteId, Version = version },
            transaction,
            cancellationToken: cancellationToken));
        await InsertHistoryAsync(
            connection,
            transaction,
            quoteId,
            version,
            ToDatabaseStatus(currentStatus),
            ToDatabaseStatus(nextStatus),
            note,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetAsync(quoteId, version, cancellationToken);
    }

    private static async Task InsertVersionAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        long quoteId,
        int version,
        QuoteDraft draft,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO quote_versions
                (quote_id, version_number, status, customer_name, customer_email, customer_phone,
                 customer_address, currency, valid_until, notes, subtotal, tax_amount, total)
            VALUES
                (@QuoteId, @Version, 'draft', @CustomerName, @CustomerEmail, @CustomerPhone,
                 @CustomerAddress, 'MXN', @ValidUntil, @Notes, @Subtotal, @TaxAmount, @Total)
            """,
            new
            {
                QuoteId = quoteId,
                Version = version,
                draft.CustomerName,
                draft.CustomerEmail,
                draft.CustomerPhone,
                draft.CustomerAddress,
                draft.ValidUntil,
                draft.Notes,
                draft.Totals.Subtotal,
                draft.Totals.TaxAmount,
                draft.Totals.Total
            },
            transaction,
            cancellationToken: cancellationToken));

        foreach (var line in draft.Lines)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO quote_items
                    (quote_id, version_number, product_id, sku, product_name, description, quantity,
                     unit_price, tax_rate, subtotal, tax_amount, total,
                     elevator_capacity_id, elevator_stop_price_id, elevator_persons, elevator_load_kg,
                     elevator_stops, elevator_travel_meters, elevator_pit_mm, elevator_overhead_mm)
                VALUES
                    (@QuoteId, @Version, @ProductId, @Sku, @Name, @Description, @Quantity,
                     @UnitPrice, @TaxRate, @Subtotal, @TaxAmount, @Total,
                     @ElevatorCapacityId, @ElevatorStopPriceId, @ElevatorPersons, @ElevatorLoadKg,
                     @ElevatorStops, @ElevatorTravelMeters, @ElevatorPitMm, @ElevatorOverheadMm)
                """,
                new
                {
                    QuoteId = quoteId,
                    Version = version,
                    line.ProductId,
                    line.Sku,
                    line.Name,
                    line.Description,
                    line.Quantity,
                    line.UnitPrice,
                    line.TaxRate,
                    line.Subtotal,
                    line.TaxAmount,
                    line.Total,
                    ElevatorCapacityId = line.Elevator?.CapacityId,
                    ElevatorStopPriceId = line.Elevator?.StopPriceId,
                    ElevatorPersons = line.Elevator?.Persons,
                    ElevatorLoadKg = line.Elevator?.LoadKg,
                    ElevatorStops = line.Elevator?.Stops,
                    ElevatorTravelMeters = line.Elevator?.TravelMeters,
                    ElevatorPitMm = line.Elevator?.PitMm,
                    ElevatorOverheadMm = line.Elevator?.OverheadMm
                },
                transaction,
                cancellationToken: cancellationToken));
        }

        await InsertHistoryAsync(connection, transaction, quoteId, version, null, "draft", null, cancellationToken);
    }

    private static Task<int> InsertHistoryAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        long quoteId,
        int version,
        string? fromStatus,
        string toStatus,
        string? note,
        CancellationToken cancellationToken) =>
        connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO quote_status_history (quote_id, version_number, from_status, to_status, note)
            VALUES (@QuoteId, @Version, @FromStatus, @ToStatus, @Note)
            """,
            new { QuoteId = quoteId, Version = version, FromStatus = fromStatus, ToStatus = toStatus, Note = note },
            transaction,
            cancellationToken: cancellationToken));

    private static string ToDatabaseStatus(QuoteStatus status) => status.ToString().ToLowerInvariant();

    private sealed class QuoteHeaderRow
    {
        public long Id { get; init; }
        public string Number { get; init; } = string.Empty;
        public int Version { get; init; }
        public string Status { get; init; } = string.Empty;
        public string CustomerName { get; init; } = string.Empty;
        public string? CustomerEmail { get; init; }
        public string? CustomerPhone { get; init; }
        public string? CustomerAddress { get; init; }
        public string Currency { get; init; } = "MXN";
        public DateTime? ValidUntil { get; init; }
        public string? Notes { get; init; }
        public decimal Subtotal { get; init; }
        public decimal TaxAmount { get; init; }
        public decimal Total { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? SentAt { get; init; }
    }

    private sealed class VersionStatusRow
    {
        public int Version { get; init; }
        public string Status { get; init; } = string.Empty;
    }

    private sealed class QuoteSummaryRow
    {
        public long Id { get; init; }
        public string Number { get; init; } = string.Empty;
        public int Version { get; init; }
        public string Status { get; init; } = string.Empty;
        public string CustomerName { get; init; } = string.Empty;
        public string? CustomerEmail { get; init; }
        public string? CustomerPhone { get; init; }
        public decimal Total { get; init; }
        public string Currency { get; init; } = "MXN";
        public DateTime CreatedAt { get; init; }
        public DateTime? SentAt { get; init; }
        public int ItemCount { get; init; }
    }

    private sealed class QuoteItemRow
    {
        public long? ItemId { get; set; }
        public long? ProductId { get; set; }
        public string? Sku { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TaxRate { get; set; }
        public decimal Subtotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal Total { get; set; }
        public long? ElevatorCapacityId { get; set; }
        public long? ElevatorStopPriceId { get; set; }
        public int? ElevatorPersons { get; set; }
        public int? ElevatorLoadKg { get; set; }
        public short? ElevatorStops { get; set; }
        public short? ElevatorTravelMeters { get; set; }
        public int? ElevatorPitMm { get; set; }
        public int? ElevatorOverheadMm { get; set; }
    }
}