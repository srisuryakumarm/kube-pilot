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
using DomainApplication = KubePilot.Domain.Entities.Application;

namespace KubePilot.Application.Services;

public sealed class ApplicationService(
    IApplicationRepository applicationRepository,
    IClusterRepository clusterRepository,
    IAuditEventRepository auditEventRepository,
    IValidator<CreateApplicationRequest> createValidator,
    IValidator<UpdateApplicationRequest> updateValidator,
    IOptions<KubernetesOptions> kubernetesOptions,
    ILogger<ApplicationService> logger) : IApplicationService
{
    public async Task<IReadOnlyList<ApplicationDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var apps = await applicationRepository.GetAllAsync(cancellationToken);
        return apps.Select(ToDto).ToList();
    }

    public async Task<ApplicationDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var app = await applicationRepository.GetByIdAsync(id, includeDeployments: true, cancellationToken)
            ?? throw new NotFoundException($"Application '{id}' was not found.");

        var deployments = app.Deployments
            .OrderByDescending(d => d.RequestedAt)
            .Select(d => DeploymentService.ToDto(d, app.Name, d.Cluster?.Name ?? app.Cluster?.Name ?? string.Empty))
            .ToList();

        return new ApplicationDetailDto(
            app.Id,
            app.Name,
            app.Description,
            app.RepositoryUrl,
            app.ContainerImage,
            app.DefaultImageTag,
            app.ContainerPort,
            app.ClusterId,
            app.Cluster?.Name ?? string.Empty,
            app.Namespace,
            app.Status.ToString(),
            app.CreatedAt,
            app.UpdatedAt,
            deployments);
    }

    public async Task<ApplicationDto> CreateAsync(CreateApplicationRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var cluster = await clusterRepository.GetByIdAsync(request.ClusterId, cancellationToken)
            ?? throw new NotFoundException($"Cluster '{request.ClusterId}' was not found.");

        var targetNamespace = string.IsNullOrWhiteSpace(request.Namespace)
            ? cluster.DefaultNamespace
            : request.Namespace.Trim().ToLowerInvariant();

        EnsureNamespaceAllowed(targetNamespace);

        var name = request.Name.Trim();
        if (await applicationRepository.ExistsAsync(cluster.Id, targetNamespace, name, null, cancellationToken))
        {
            throw new ConflictException(
                $"An application named '{name}' already exists in cluster '{cluster.Name}' namespace '{targetNamespace}'.");
        }

        var now = DateTimeOffset.UtcNow;
        var app = new DomainApplication
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = NullIfWhiteSpace(request.Description),
            RepositoryUrl = NullIfWhiteSpace(request.RepositoryUrl),
            ContainerImage = request.ContainerImage.Trim(),
            DefaultImageTag = request.DefaultImageTag.Trim(),
            ContainerPort = request.ContainerPort,
            ClusterId = cluster.Id,
            Namespace = targetNamespace,
            Status = ApplicationStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
            Cluster = cluster
        };

        await applicationRepository.AddAsync(app, cancellationToken);
        await auditEventRepository.AddAsync(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EventType = "ApplicationCreated",
            EntityType = "Application",
            EntityId = app.Id,
            Description = $"Created application '{app.Name}' targeting '{cluster.Name}' ({targetNamespace}) with image '{app.ContainerImage}:{app.DefaultImageTag}'.",
            CreatedAt = now
        }, cancellationToken);

        logger.LogInformation("Created application {ApplicationId} ({ApplicationName}) in cluster {ClusterName}/{Namespace}",
            app.Id, app.Name, cluster.Name, targetNamespace);

        return ToDto(app);
    }

    public async Task<ApplicationDto> UpdateAsync(Guid id, UpdateApplicationRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var app = await applicationRepository.GetByIdAsync(id, includeDeployments: false, cancellationToken)
            ?? throw new NotFoundException($"Application '{id}' was not found.");

        var cluster = await clusterRepository.GetByIdAsync(request.ClusterId, cancellationToken)
            ?? throw new NotFoundException($"Cluster '{request.ClusterId}' was not found.");

        var targetNamespace = string.IsNullOrWhiteSpace(request.Namespace)
            ? cluster.DefaultNamespace
            : request.Namespace.Trim().ToLowerInvariant();

        EnsureNamespaceAllowed(targetNamespace);

        var name = request.Name.Trim();
        if (await applicationRepository.ExistsAsync(cluster.Id, targetNamespace, name, id, cancellationToken))
        {
            throw new ConflictException(
                $"An application named '{name}' already exists in cluster '{cluster.Name}' namespace '{targetNamespace}'.");
        }

        app.Name = name;
        app.Description = NullIfWhiteSpace(request.Description);
        app.RepositoryUrl = NullIfWhiteSpace(request.RepositoryUrl);
        app.ContainerImage = request.ContainerImage.Trim();
        app.DefaultImageTag = request.DefaultImageTag.Trim();
        app.ContainerPort = request.ContainerPort;
        app.ClusterId = cluster.Id;
        app.Namespace = targetNamespace;
        app.Cluster = cluster;
        app.UpdatedAt = DateTimeOffset.UtcNow;

        await applicationRepository.UpdateAsync(app, cancellationToken);
        await auditEventRepository.AddAsync(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EventType = "ApplicationUpdated",
            EntityType = "Application",
            EntityId = app.Id,
            Description = $"Updated application '{app.Name}' targeting '{cluster.Name}' ({targetNamespace}).",
            CreatedAt = DateTimeOffset.UtcNow
        }, cancellationToken);

        return ToDto(app);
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

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ApplicationDto ToDto(DomainApplication app) => new(
        app.Id,
        app.Name,
        app.Description,
        app.RepositoryUrl,
        app.ContainerImage,
        app.DefaultImageTag,
        app.ContainerPort,
        app.ClusterId,
        app.Cluster?.Name ?? string.Empty,
        app.Namespace,
        app.Status.ToString(),
        app.CreatedAt,
        app.UpdatedAt,
        app.Deployments.Count);
}
