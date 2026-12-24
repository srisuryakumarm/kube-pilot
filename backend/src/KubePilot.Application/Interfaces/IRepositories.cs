using KubePilot.Application.DTOs;
using KubePilot.Domain.Entities;
using DomainApplication = KubePilot.Domain.Entities.Application;

namespace KubePilot.Application.Interfaces;

public interface IClusterRepository
{
    Task<IReadOnlyList<Cluster>> GetAllAsync(CancellationToken cancellationToken);
    Task<Cluster?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByNameAsync(string name, Guid? excludeId, CancellationToken cancellationToken);
    Task<bool> ExistsByContextNameAsync(string contextName, Guid? excludeId, CancellationToken cancellationToken);
    Task AddAsync(Cluster cluster, CancellationToken cancellationToken);
    Task UpdateAsync(Cluster cluster, CancellationToken cancellationToken);
}

public interface IApplicationRepository
{
    Task<IReadOnlyList<DomainApplication>> GetAllAsync(CancellationToken cancellationToken);
    Task<DomainApplication?> GetByIdAsync(Guid id, bool includeDeployments, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(Guid clusterId, string @namespace, string name, Guid? excludeId, CancellationToken cancellationToken);
    Task AddAsync(DomainApplication application, CancellationToken cancellationToken);
    Task UpdateAsync(DomainApplication application, CancellationToken cancellationToken);
}

public interface IDeploymentRepository
{
    Task<IReadOnlyList<Deployment>> GetAllAsync(Guid? applicationId, Guid? clusterId, int limit, CancellationToken cancellationToken);
    Task<Deployment?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Deployment deployment, CancellationToken cancellationToken);
    Task UpdateAsync(Deployment deployment, CancellationToken cancellationToken);
}

public interface IAuditEventRepository
{
    Task AddAsync(AuditEvent auditEvent, CancellationToken cancellationToken);
}

public interface IDashboardQueryRepository
{
    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken);
}

public interface IDatabaseHealthProbe
{
    Task<(bool IsReady, string Message)> CheckReadinessAsync(CancellationToken cancellationToken);
}
