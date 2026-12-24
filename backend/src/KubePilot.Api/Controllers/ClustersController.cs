using Microsoft.AspNetCore.Mvc;
using KubePilot.Application.DTOs;
using KubePilot.Application.Interfaces;

namespace KubePilot.Api.Controllers;

[ApiController]
[Route("api/clusters")]
public sealed class ClustersController(IClusterService clusterService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ClusterDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClusterDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await clusterService.GetAllAsync(cancellationToken));

    [HttpGet("contexts")]
    [ProducesResponseType(typeof(IReadOnlyList<AvailableClusterContextDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AvailableClusterContextDto>>> GetAvailableContexts(CancellationToken cancellationToken) =>
        Ok(await clusterService.GetAvailableContextsAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ClusterDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClusterDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await clusterService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType(typeof(ClusterDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClusterDto>> Create(
        [FromBody] CreateClusterRequest request,
        CancellationToken cancellationToken)
    {
        var created = await clusterService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ClusterDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClusterDto>> Update(
        Guid id,
        [FromBody] UpdateClusterRequest request,
        CancellationToken cancellationToken) =>
        Ok(await clusterService.UpdateAsync(id, request, cancellationToken));

    [HttpGet("{id:guid}/health")]
    [ProducesResponseType(typeof(ClusterHealthResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClusterHealthResultDto>> CheckHealth(Guid id, CancellationToken cancellationToken) =>
        Ok(await clusterService.CheckHealthAsync(id, cancellationToken));
}
