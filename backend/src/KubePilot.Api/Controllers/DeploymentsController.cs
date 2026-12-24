using Microsoft.AspNetCore.Mvc;
using KubePilot.Application.DTOs;
using KubePilot.Application.Interfaces;

namespace KubePilot.Api.Controllers;

[ApiController]
[Route("api/deployments")]
public sealed class DeploymentsController(IDeploymentService deploymentService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DeploymentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DeploymentDto>>> GetAll(
        [FromQuery] Guid? applicationId,
        [FromQuery] Guid? clusterId,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default) =>
        Ok(await deploymentService.GetAllAsync(applicationId, clusterId, limit, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DeploymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeploymentDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await deploymentService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType(typeof(DeploymentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeploymentDto>> Create(
        [FromBody] CreateDeploymentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await deploymentService.DeployAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }
}
