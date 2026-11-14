namespace Altius.Api.Application.ElevatorConfiguration;

public sealed class ElevatorConfigurationService(IElevatorConfigurationRepository repository)
{
    public Task<ElevatorOptionsView?> GetOptionsAsync(long modelId, CancellationToken cancellationToken) =>
        repository.GetOptionsAsync(modelId, cancellationToken);
}
