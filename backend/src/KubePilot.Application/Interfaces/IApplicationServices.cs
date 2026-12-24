using KubePilot.Application.DTOs;

namespace KubePilot.Application.Interfaces;

public interface IClusterService
{
    Task<IReadOnlyList<ClusterDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<ClusterDto> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<AvailableClusterContextDto>> GetAvailableContextsAsync(CancellationToken cancellationToken);
    Task<ClusterDto> CreateAsync(CreateClusterRequest request, CancellationToken cancellationToken);
    Task<ClusterDto> UpdateAsync(Guid id, UpdateClusterRequest request, CancellationToken cancellationToken);
    Task<ClusterHealthResultDto> CheckHealthAsync(Guid id, CancellationToken cancellationToken);
}

public interface IApplicationService
{
    Task<IReadOnlyList<ApplicationDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<ApplicationDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ApplicationDto> CreateAsync(CreateApplicationRequest request, CancellationToken cancellationToken);
    Task<ApplicationDto> UpdateAsync(Guid id, UpdateApplicationRequest request, CancellationToken cancellationToken);
}

public interface IDeploymentService
{
    Task<IReadOnlyList<DeploymentDto>> GetAllAsync(Guid? applicationId, Guid? clusterId, int limit, CancellationToken cancellationToken);
    Task<DeploymentDto> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<DeploymentDto> DeployAsync(CreateDeploymentRequest request, CancellationToken cancellationToken);
}

public interface IDashboardService
{
    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken);
}
