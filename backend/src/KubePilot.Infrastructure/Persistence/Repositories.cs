using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using KubePilot.Application.DTOs;
using KubePilot.Application.Interfaces;
using KubePilot.Domain.Entities;
using KubePilot.Domain.Enums;
using DomainApplication = KubePilot.Domain.Entities.Application;

namespace KubePilot.Infrastructure.Persistence;

public sealed class ClusterRepository(KubePilotDbContext dbContext) : IClusterRepository
{
    public async Task<IReadOnlyList<Cluster>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Clusters
            .Include(c => c.Applications)
            .OrderBy(c => c.Name)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<Cluster?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.Clusters
            .Include(c => c.Applications)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, Guid? excludeId, CancellationToken cancellationToken) =>
        dbContext.Clusters.AnyAsync(
            c => c.Name == name && (!excludeId.HasValue || c.Id != excludeId.Value),
            cancellationToken);

    public Task<bool> ExistsByContextNameAsync(string contextName, Guid? excludeId, CancellationToken cancellationToken) =>
        dbContext.Clusters.AnyAsync(
            c => c.ContextName == contextName && (!excludeId.HasValue || c.Id != excludeId.Value),
            cancellationToken);

    public async Task AddAsync(Cluster cluster, CancellationToken cancellationToken)
    {
        dbContext.Clusters.Add(cluster);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Cluster cluster, CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class ApplicationRepository(KubePilotDbContext dbContext) : IApplicationRepository
{
    public async Task<IReadOnlyList<DomainApplication>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Applications
            .Include(a => a.Cluster)
            .Include(a => a.Deployments)
            .OrderBy(a => a.Name)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<DomainApplication?> GetByIdAsync(Guid id, bool includeDeployments, CancellationToken cancellationToken)
    {
        IQueryable<DomainApplication> query = dbContext.Applications.Include(a => a.Cluster);
        if (includeDeployments)
        {
            query = query
                .Include(a => a.Deployments)
                .ThenInclude(d => d.Cluster);
        }

        return await query.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid clusterId, string @namespace, string name, Guid? excludeId, CancellationToken cancellationToken) =>
        dbContext.Applications.AnyAsync(
            a => a.ClusterId == clusterId
                 && a.Namespace == @namespace
                 && a.Name == name
                 && (!excludeId.HasValue || a.Id != excludeId.Value),
            cancellationToken);

    public async Task AddAsync(DomainApplication application, CancellationToken cancellationToken)
    {
        dbContext.Applications.Add(application);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(DomainApplication application, CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class DeploymentRepository(KubePilotDbContext dbContext) : IDeploymentRepository
{
    public async Task<IReadOnlyList<Deployment>> GetAllAsync(
        Guid? applicationId,
        Guid? clusterId,
        int limit,
        CancellationToken cancellationToken)
    {
        IQueryable<Deployment> query = dbContext.Deployments
            .Include(d => d.Application)
            .Include(d => d.Cluster)
            .AsNoTracking();

        if (applicationId.HasValue)
        {
            query = query.Where(d => d.ApplicationId == applicationId.Value);
        }

        if (clusterId.HasValue)
        {
            query = query.Where(d => d.ClusterId == clusterId.Value);
        }

        return await query
            .OrderByDescending(d => d.RequestedAt)
            .Take(Math.Clamp(limit, 1, 200))
            .ToListAsync(cancellationToken);
    }

    public async Task<Deployment?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.Deployments
            .Include(d => d.Application)
            .Include(d => d.Cluster)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task AddAsync(Deployment deployment, CancellationToken cancellationToken)
    {
        dbContext.Deployments.Add(deployment);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Deployment deployment, CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class AuditEventRepository(KubePilotDbContext dbContext) : IAuditEventRepository
{
    public async Task AddAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        dbContext.AuditEvents.Add(auditEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class DashboardQueryRepository(KubePilotDbContext dbContext) : IDashboardQueryRepository
{
    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken)
    {
        // Use the canonical PostgreSQL reporting function in the pilot schema.
        var summary = await ReadSummaryFunctionAsync(cancellationToken);

        var clusters = await dbContext.Clusters
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new ClusterHealthOverviewDto(
                c.Id,
                c.Name,
                c.ContextName,
                c.DefaultNamespace,
                c.Status.ToString(),
                c.KubernetesVersion,
                c.LastHealthCheckAt,
                c.Applications.Count,
                c.Deployments.Count(d => d.Status == DeploymentStatus.Failed || d.Status == DeploymentStatus.TimedOut)))
            .ToListAsync(cancellationToken);

        var applications = await dbContext.Applications
            .AsNoTracking()
            .Include(a => a.Cluster)
            .Include(a => a.Deployments)
            .OrderBy(a => a.Name)
            .ToListAsync(cancellationToken);

        var applicationOverviews = applications
            .Select(a =>
            {
                var latest = a.Deployments.OrderByDescending(d => d.RequestedAt).FirstOrDefault();
                return new ApplicationStatusOverviewDto(
                    a.Id,
                    a.Name,
                    a.Cluster?.Name ?? string.Empty,
                    a.Namespace,
                    a.ContainerImage,
                    a.DefaultImageTag,
                    a.Status.ToString(),
                    latest?.Status.ToString(),
                    latest?.RequestedAt);
            })
            .ToList();

        var recentDeployments = await dbContext.Deployments
            .AsNoTracking()
            .Include(d => d.Application)
            .Include(d => d.Cluster)
            .OrderByDescending(d => d.RequestedAt)
            .Take(10)
            .Select(d => new RecentDeploymentDto(
                d.Id,
                d.ApplicationId,
                d.Application != null ? d.Application.Name : string.Empty,
                d.ClusterId,
                d.Cluster != null ? d.Cluster.Name : string.Empty,
                d.Version,
                d.Image,
                d.Namespace,
                d.Status.ToString(),
                d.Replicas,
                d.ReadyReplicas,
                d.RequestedAt,
                d.CompletedAt))
            .ToListAsync(cancellationToken);

        return new DashboardDto(summary, clusters, applicationOverviews, recentDeployments);
    }

    private async Task<DashboardSummaryDto> ReadSummaryFunctionAsync(CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT total_clusters, connected_clusters, total_applications, active_deployments, failed_deployments FROM pilot.fn_get_dashboard_summary();";
            command.CommandType = CommandType.Text;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return new DashboardSummaryDto(
                    reader.GetInt64(0),
                    reader.GetInt64(1),
                    reader.GetInt64(2),
                    reader.GetInt64(3),
                    reader.GetInt64(4));
            }

            return new DashboardSummaryDto(0, 0, 0, 0, 0);
        }
        finally
        {
            if (shouldClose && connection.State == ConnectionState.Open)
            {
                await connection.CloseAsync();
            }
        }
    }
}
