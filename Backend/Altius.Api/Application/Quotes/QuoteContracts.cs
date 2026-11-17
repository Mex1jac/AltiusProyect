using Altius.Api.Domain.Quotes;

namespace Altius.Api.Application.Quotes;

public sealed record QuoteCustomerRequest(
    string Name,
    string? Email,
    string? Phone,
    string? Address);

public sealed record QuoteLineRequest(
    long? ProductId,
    string? Name,
    string? Sku,
    string? Description,
    decimal Quantity,
    decimal? UnitPrice,
    decimal TaxRate = 16,
    int? Persons = null,
    int? Floors = null);

public sealed record CreateQuoteRequest(
    QuoteCustomerRequest Customer,
    DateTime? ValidUntil,
    string? Notes,
    IReadOnlyList<QuoteLineRequest> Lines);

public sealed record PublicQuoteLineRequest(
    long ProductId,
    decimal Quantity,
    int? Persons = null,
    int? Floors = null);

public sealed record CreatePublicQuoteRequest(
    string CustomerName,
    string? Email,
    string? Phone,
    IReadOnlyList<PublicQuoteLineRequest> Lines);

public sealed record PublicQuoteRequestAccepted(string QuoteNumber);

public sealed record QuoteItemView(
    long? ProductId,
    string? Sku,
    string Name,
    string? Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal TaxRate,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    long? ElevatorCapacityId = null,
    long? ElevatorStopPriceId = null,
    int? ElevatorPersons = null,
    int? ElevatorLoadKg = null,
    short? ElevatorStops = null,
    short? ElevatorTravelMeters = null,
    int? ElevatorPitMm = null,
    int? ElevatorOverheadMm = null,
    long? ItemId = null);

public sealed record QuoteSummaryView(
    long Id,
    string Number,
    int Version,
    QuoteStatus Status,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    decimal Total,
    string Currency,
    DateTime CreatedAt,
    DateTime? SentAt,
    int ItemCount);

public sealed record QuotePageView(
    IReadOnlyList<QuoteSummaryView> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record UpdateQuoteLineRequest(
    long ItemId,
    decimal Quantity,
    decimal UnitPrice);

public sealed record UpdateQuoteLinesRequest(IReadOnlyList<UpdateQuoteLineRequest> Lines);

public sealed record QuoteHistoryView(
    string? FromStatus,
    string ToStatus,
    DateTime CreatedAt,
    string? Note);

public sealed record QuoteView(
    long Id,
    string Number,
    int Version,
    QuoteStatus Status,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    string? CustomerAddress,
    string Currency,
    DateTime? ValidUntil,
    string? Notes,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    DateTime CreatedAt,
    DateTime? SentAt,
    IReadOnlyList<QuoteItemView> Items,
    IReadOnlyList<QuoteHistoryView> History);

public sealed record QuoteDraft(
    string Number,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    string? CustomerAddress,
    DateTime? ValidUntil,
    string? Notes,
    IReadOnlyList<QuoteLineSnapshot> Lines,
    QuoteTotals Totals);