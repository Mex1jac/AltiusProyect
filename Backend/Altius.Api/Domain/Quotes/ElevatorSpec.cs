namespace Altius.Api.Domain.Quotes;

/// <summary>
/// Resolved elevator configuration for a quote line. The identifiers point to
/// the price list rows and the values are a snapshot taken when the quote is
/// created, so later price list edits never change an issued quote.
/// </summary>
public sealed record ElevatorSpec(
    long CapacityId,
    long StopPriceId,
    int Persons,
    int LoadKg,
    short Stops,
    short TravelMeters,
    int PitMm,
    int? OverheadMm);
