using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using KubePilot.Application.DTOs;
using KubePilot.Application.Interfaces;
using KubePilot.Application.Options;
using KubePilot.Domain.Entities;
using KubePilot.Domain.Enums;
using KubePilot.Domain.Exceptions;
using KubePilot.Domain.Rules;

namespace KubePilot.Application.Services;

public sealed class ClusterService(
    IClusterRepository clusterRepository,
    IAuditEventRepository auditEventRepository,
    IKubernetesClusterService kubernetesClusterService,
    IKubernetesHealthService kubernetesHealthService,
    IValidator<CreateClusterRequest> createValidator,
    IValidator<UpdateClusterRequest> updateValidator,
    IOptions<KubernetesOptions> kubernetesOptions,
    ILogger<ClusterService> logger) : IClusterService
{
    public async Task<IReadOnlyList<ClusterDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var clusters = await clusterRepository.GetAllAsync(cancellationToken);
        return clusters.Select(ToDto).ToList();
    }

    public async Task<ClusterDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var cluster = await clusterRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Cluster '{id}' was not found.");

        return ToDto(cluster);
    }

    public async Task<IReadOnlyList<AvailableClusterContextDto>> GetAvailableContextsAsync(CancellationToken cancellationToken)
    {
        var registered = await clusterRepository.GetAllAsync(cancellationToken);
        var registeredContexts = new HashSet<string>(
            registered.Select(c => c.ContextName),
            StringComparer.OrdinalIgnoreCase);

        return kubernetesClusterService.GetAvailableContexts()
            .Select(ctx => new AvailableClusterContextDto(
                ctx.ContextName,
                ctx.ApiServerEndpoint,
                ctx.IsCurrentContext,
                registeredContexts.Contains(ctx.ContextName)))
            .ToList();
    }

    public async Task<ClusterDto> CreateAsync(CreateClusterRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var name = request.Name.Trim();
        var contextName = request.ContextName.Trim();
        var targetNamespace = string.IsNullOrWhiteSpace(request.DefaultNamespace)
            ? kubernetesOptions.Value.DefaultNamespace
            : request.DefaultNamespace.Trim().ToLowerInvariant();

        EnsureNamespaceAllowed(targetNamespace);

        if (await clusterRepository.ExistsByNameAsync(name, null, cancellationToken))
        {
            throw new ConflictException($"A cluster named '{name}' is already registered.");
        }

        if (await clusterRepository.ExistsByContextNameAsync(contextName, null, cancellationToken))
        {
            throw new ConflictException($"Kubernetes context '{contextName}' is already registered.");
        }

        var contextInfo = kubernetesClusterService.FindContext(contextName);
        var health = await kubernetesHealthService.CheckConnectivityAsync(contextName, targetNamespace, cancellationToken);
        var now = DateTimeOffset.UtcNow;

        var cluster = new Cluster
        {
            Id = Guid.NewGuid(),
            Name = name,
            ContextName = contextName,
            ApiServerEndpoint = health.ApiServerEndpoint ?? contextInfo?.ApiServerEndpoint,
            KubernetesVersion = health.KubernetesVersion,
            DefaultNamespace = targetNamespace,
            Status = health.Status,
            LastHealthCheckAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        await clusterRepository.AddAsync(cluster, cancellationToken);
        await auditEventRepository.AddAsync(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EventType = "ClusterRegistered",
            EntityType = "Cluster",
            EntityId = cluster.Id,
            Description = $"Registered cluster '{cluster.Name}' for context '{cluster.ContextName}' targeting namespace '{cluster.DefaultNamespace}'. Status: {cluster.Status}.",
            CreatedAt = now
        }, cancellationToken);

        logger.LogInformation("Registered cluster {ClusterId} ({ClusterName}) for context {ContextName} with status {Status}",
            cluster.Id, cluster.Name, cluster.ContextName, cluster.Status);

        return ToDto(cluster);
    }

    public async Task<ClusterDto> UpdateAsync(Guid id, UpdateClusterRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var cluster = await clusterRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Cluster '{id}' was not found.");

        var name = request.Name.Trim();
        var contextName = request.ContextName.Trim();
        var targetNamespace = string.IsNullOrWhiteSpace(request.DefaultNamespace)
            ? kubernetesOptions.Value.DefaultNamespace
            : request.DefaultNamespace.Trim().ToLowerInvariant();

        EnsureNamespaceAllowed(targetNamespace);

        if (await clusterRepository.ExistsByNameAsync(name, id, cancellationToken))
        {
            throw new ConflictException($"A cluster named '{name}' is already registered.");
        }

        if (await clusterRepository.ExistsByContextNameAsync(contextName, id, cancellationToken))
        {
            throw new ConflictException($"Kubernetes context '{contextName}' is already registered.");
        }

        var contextInfo = kubernetesClusterService.FindContext(contextName);
        cluster.Name = name;
        cluster.ContextName = contextName;
        cluster.DefaultNamespace = targetNamespace;
        cluster.ApiServerEndpoint = contextInfo?.ApiServerEndpoint ?? cluster.ApiServerEndpoint;
        cluster.UpdatedAt = DateTimeOffset.UtcNow;

        await clusterRepository.UpdateAsync(cluster, cancellationToken);
        await auditEventRepository.AddAsync(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EventType = "ClusterUpdated",
            EntityType = "Cluster",
            EntityId = cluster.Id,
            Description = $"Updated cluster '{cluster.Name}' (context '{cluster.ContextName}', namespace '{cluster.DefaultNamespace}').",
            CreatedAt = DateTimeOffset.UtcNow
        }, cancellationToken);

        return ToDto(cluster);
    }

    public async Task<ClusterHealthResultDto> CheckHealthAsync(Guid id, CancellationToken cancellationToken)
    {
        var cluster = await clusterRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Cluster '{id}' was not found.");

        var health = await kubernetesHealthService.CheckConnectivityAsync(
            cluster.ContextName,
            cluster.DefaultNamespace,
            cancellationToken);

        var now = DateTimeOffset.UtcNow;
        cluster.Status = health.Status;
        cluster.KubernetesVersion = health.KubernetesVersion ?? cluster.KubernetesVersion;
        cluster.ApiServerEndpoint = health.ApiServerEndpoint ?? cluster.ApiServerEndpoint;
        cluster.LastHealthCheckAt = now;
        cluster.UpdatedAt = now;

        await clusterRepository.UpdateAsync(cluster, cancellationToken);
        await auditEventRepository.AddAsync(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EventType = "ClusterHealthChecked",
            EntityType = "Cluster",
            EntityId = cluster.Id,
            Description = $"Health check for '{cluster.Name}' completed: {health.Status}. {health.Message}",
            CreatedAt = now
        }, cancellationToken);

        return new ClusterHealthResultDto(
            cluster.Id,
            cluster.ContextName,
            health.Status.ToString(),
            health.IsReachable,
            health.NamespaceExists,
            cluster.DefaultNamespace,
            health.KubernetesVersion,
            health.ApiServerEndpoint,
            health.Message,
            now);
    }

    private void EnsureNamespaceAllowed(string targetNamespace)
    {
        if (KubernetesNaming.IsReservedNamespace(targetNamespace))
        {
            throw new ForbiddenNamespaceException(
                $"Namespace '{targetNamespace}' is a reserved Kubernetes namespace and cannot be targeted.");
        }

        if (!kubernetesOptions.Value.IsNamespaceAllowed(targetNamespace))
        {
            var allowed = string.Join(", ", kubernetesOptions.Value.AllowedNamespaces);
            throw new ForbiddenNamespaceException(
                $"Namespace '{targetNamespace}' is not in the configured allowed namespaces ({allowed}).");
        }
    }

    private static ClusterDto ToDto(Cluster cluster) => new(
        cluster.Id,
        cluster.Name,
        cluster.ContextName,
        cluster.ApiServerEndpoint,
        cluster.KubernetesVersion,
        cluster.DefaultNamespace,
        cluster.Status.ToString(),
        cluster.LastHealthCheckAt,
        cluster.CreatedAt,
        cluster.UpdatedAt,
        cluster.Applications.Count);
}
