using Microsoft.AspNetCore.Mvc;
using KubePilot.Application.Interfaces;

namespace KubePilot.Api.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController(IDatabaseHealthProbe databaseHealthProbe) : ControllerBase
{
    [HttpGet("live")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Live() => Ok(new
    {
        status = "Healthy",
        service = "KubePilot.Api",
        timestamp = DateTimeOffset.UtcNow
    });

    [HttpGet("ready")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var (isReady, message) = await databaseHealthProbe.CheckReadinessAsync(cancellationToken);
        var payload = new
        {
            status = isReady ? "Ready" : "Unready",
            database = isReady ? "Healthy" : "Unhealthy",
            message,
            timestamp = DateTimeOffset.UtcNow
        };

        return isReady ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
