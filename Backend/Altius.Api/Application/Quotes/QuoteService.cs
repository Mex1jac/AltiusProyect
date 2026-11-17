using Altius.Api.Application.Catalog;
using Altius.Api.Application.Common;
using Altius.Api.Application.ElevatorConfiguration;
using Altius.Api.Domain.Catalog;
using Altius.Api.Domain.Quotes;

namespace Altius.Api.Application.Quotes;

public sealed class QuoteService(
    IQuoteRepository quoteRepository,
    ICatalogRepository catalogRepository,
    IElevatorConfigurationRepository elevatorRepository,
    IQuotePdfGenerator pdfGenerator)
{
    public Task<QuoteView?> GetAsync(long quoteId, int? version, CancellationToken cancellationToken) =>
        quoteRepository.GetAsync(quoteId, version, cancellationToken);

    public async Task<QuotePageView> ListAsync(
        string? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        QuoteStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<QuoteStatus>(status, ignoreCase: true, out var value) ||
                !Enum.IsDefined(value))
            {
                throw new ArgumentException("The requested quote status is invalid.");
            }

            parsedStatus = value;
        }

        return await quoteRepository.ListAsync(
            parsedStatus,
            string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
            page < 1 ? 1 : page,
            pageSize is < 1 or > 100 ? 20 : pageSize,
            cancellationToken);
    }

    public async Task<QuoteDocument?> GetPdfAsync(
        long quoteId,
        int version,
        CancellationToken cancellationToken)
    {
        var quote = await quoteRepository.GetAsync(quoteId, version, cancellationToken);
        if (quote is null)
        {
            return null;
        }

        return new QuoteDocument(
            pdfGenerator.Generate(quote),
            $"{quote.Number}-v{quote.Version}.pdf");
    }

    public async Task<QuoteView?> UpdateDraftLinesAsync(
        long quoteId,
        int version,
        UpdateQuoteLinesRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Lines is null || request.Lines.Count == 0)
        {
            throw new ArgumentException("At least one quote line is required.");
        }

        if (request.Lines.Select(line => line.ItemId).Distinct().Count() != request.Lines.Count)
        {
            throw new ArgumentException("Quote lines cannot be repeated.");
        }

        foreach (var line in request.Lines)
        {
            if (line.ItemId <= 0 || line.Quantity <= 0 || line.UnitPrice < 0)
            {
                throw new ArgumentException("Every quote line requires a positive quantity and a non-negative price.");
            }
        }

        return await quoteRepository.UpdateDraftLinesAsync(quoteId, version, request.Lines, cancellationToken);
    }

    public async Task<QuoteView> CreateAsync(CreateQuoteRequest request, CancellationToken cancellationToken)
    {
        var draft = await CreateDraftAsync(request, cancellationToken);
        return await quoteRepository.CreateAsync(draft, cancellationToken);
    }

    public Task<QuoteView> CreatePublicRequestAsync(
        CreatePublicQuoteRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            throw new ArgumentException("Customer name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Email) && string.IsNullOrWhiteSpace(request.Phone))
        {
            throw new ArgumentException("A customer email or phone number is required.");
        }

        if (request.Lines is null || request.Lines.Count == 0)
        {
            throw new ArgumentException("At least one product is required.");
        }

        if (request.Lines.Count > 100)
        {
            throw new ArgumentException("A quote cannot contain more than 100 lines.");
        }

        var quoteRequest = new CreateQuoteRequest(
            new QuoteCustomerRequest(request.CustomerName, request.Email, request.Phone, null),
            null,
            null,
            request.Lines.Select(line => new QuoteLineRequest(
                line.ProductId,
                null,
                null,
                null,
                line.Quantity,
                null,
                16,
                line.Persons,
                line.Floors)).ToArray());

        return CreateAsync(quoteRequest, cancellationToken);
    }

    public async Task<QuoteView> CreateRevisionAsync(
        long quoteId,
        CreateQuoteRequest request,
        CancellationToken cancellationToken)
    {
        var draft = await CreateDraftAsync(request, cancellationToken);
        return await quoteRepository.CreateRevisionAsync(quoteId, draft, cancellationToken);
    }

    public Task<QuoteView?> TransitionAsync(
        long quoteId,
        int version,
        QuoteStatus nextStatus,
        string? note,
        CancellationToken cancellationToken) =>
        quoteRepository.TransitionAsync(quoteId, version, nextStatus, note, cancellationToken);

    private async Task<QuoteDraft> CreateDraftAsync(CreateQuoteRequest request, CancellationToken cancellationToken)
    {
        if (request.Customer is null || string.IsNullOrWhiteSpace(request.Customer.Name))
        {
            throw new ArgumentException("Customer name is required.");
        }

        if (request.Lines is null || request.Lines.Count == 0)
        {
            throw new ArgumentException("At least one quote line is required.");
        }

        if (request.Lines.Count > 100)
        {
            throw new ArgumentException("A quote cannot contain more than 100 lines.");
        }

        var lines = new List<QuoteLineDraft>(request.Lines.Count);
        foreach (var requestedLine in request.Lines)
        {
            if (requestedLine.ProductId is long productId)
            {
                var product = await catalogRepository.GetProductAsync(productId, cancellationToken);
                if (product is not { IsActive: true })
                {
                    throw new NotFoundException($"Active product {productId} was not found.");
                }

                var elevator = await ResolveElevatorAsync(product, requestedLine, cancellationToken);
                lines.Add(new QuoteLineDraft(
                    product.Id,
                    product.Sku,
                    product.Name,
                    product.Description,
                    requestedLine.Quantity,
                    elevator?.PriceAmount ?? product.UnitPrice,
                    requestedLine.TaxRate,
                    elevator?.Spec));
            }
            else
            {
                if (requestedLine.UnitPrice is null)
                {
                    throw new ArgumentException("Manual quote lines require a unit price.");
                }

                lines.Add(new QuoteLineDraft(
                    null,
                    requestedLine.Sku,
                    requestedLine.Name ?? string.Empty,
                    requestedLine.Description,
                    requestedLine.Quantity,
                    requestedLine.UnitPrice.Value,
                    requestedLine.TaxRate));
            }
        }

        var snapshots = lines.Select(QuoteCalculator.CalculateLine).ToArray();
        var totals = new QuoteTotals(
            snapshots.Sum(line => line.Subtotal),
            snapshots.Sum(line => line.TaxAmount),
            snapshots.Sum(line => line.Total));
        var customer = request.Customer;

        return new QuoteDraft(
            $"COT-{DateTime.UtcNow:yyyy}-{Guid.NewGuid():N}"[..25].ToUpperInvariant(),
            customer.Name.Trim(),
            Normalize(customer.Email),
            Normalize(customer.Phone),
            Normalize(customer.Address),
            request.ValidUntil?.Date,
            Normalize(request.Notes),
            snapshots,
            totals);
    }

    private async Task<ElevatorSelection?> ResolveElevatorAsync(
        Product product,
        QuoteLineRequest line,
        CancellationToken cancellationToken)
    {
        if (product.ElevatorModelId is not long modelId)
        {
            return null;
        }

        if (line.Persons is not int persons || line.Floors is not int floors)
        {
            throw new ArgumentException("Persons and floors are required for this product.");
        }

        return await elevatorRepository.ResolveAsync(modelId, persons, floors, cancellationToken)
            ?? throw new ArgumentException(
                "The selected persons and floors combination is not available for this product.");
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}