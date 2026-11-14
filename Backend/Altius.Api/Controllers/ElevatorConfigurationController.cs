using Altius.Api.Application.ElevatorConfiguration;
using Microsoft.AspNetCore.Mvc;

namespace Altius.Api.Controllers;

[ApiController]
[Route("api/catalog/elevator-models")]
public sealed class ElevatorConfigurationController(ElevatorConfigurationService service) : ControllerBase
{
    /// <summary>
    /// Public options for a configurable product. Returns only the available
    /// persons values and the floors range, never weights, meters or prices.
    /// </summary>
    [HttpGet("{modelId:long}/options")]
    public async Task<IActionResult> GetOptions(long modelId, CancellationToken cancellationToken)
    {
        var options = await service.GetOptionsAsync(modelId, cancellationToken);
        return options is null ? NotFound() : Ok(options);
    }
}
