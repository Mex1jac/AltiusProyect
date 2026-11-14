using Altius.Api.Domain.Quotes;

namespace Altius.Api.Application.ElevatorConfiguration;

/// <summary>Resolved price list row for a persons/floors selection.</summary>
public sealed record ElevatorSelection(ElevatorSpec Spec, decimal? PriceAmount);

/// <summary>Minimal public payload: only what the persons and floors selects need.</summary>
public sealed record ElevatorOptionsView(
    IReadOnlyList<int> Persons,
    int MinFloors,
    int MaxFloors);

public interface IElevatorConfigurationRepository
{
    Task<ElevatorSelection?> ResolveAsync(
        long modelId,
        int persons,
        int floors,
        CancellationToken cancellationToken);

    Task<ElevatorOptionsView?> GetOptionsAsync(long modelId, CancellationToken cancellationToken);
}
