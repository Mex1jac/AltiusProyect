namespace Altius.Api.Domain.Quotes;

/// <summary>
/// Lifecycle of a quote. The API serializes it as a camelCase string
/// (configured once in <c>Program</c>) so the frontend can use stable keys.
/// </summary>
public enum QuoteStatus
{
    Draft,
    Sent,
    Accepted,
    Rejected,
    Expired,
    Superseded
}
