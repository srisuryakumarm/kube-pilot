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

public sealed class DeploymentService(
    IDeploymentRepository deploymentRepository,
    IApplicationRepository applicationRepository,
    IClusterRepository clusterRepository,
    IAuditEventRepository auditEventRepository,
    IKubernetesDeploymentService kubernetesDeploymentService,
    IValidator<CreateDeploymentRequest> createValidator,
    IOptions<KubernetesOptions> kubernetesOptions,
    ILogger<DeploymentService> logger) : IDeploymentService
{
    public async Task<IReadOnlyList<DeploymentDto>> GetAllAsync(
        Guid? applicationId,
        Guid? clusterId,
        int limit,
        CancellationToken cancellationToken)
    {
        var boundedLimit = Math.Clamp(limit, 1, 200);
        var deployments = await deploymentRepository.GetAllAsync(applicationId, clusterId, boundedLimit, cancellationToken);
        return deployments
            .Select(d => ToDto(d, d.Application?.Name ?? string.Empty, d.Cluster?.Name ?? string.Empty))
            .ToList();
    }

    public async Task<DeploymentDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var deployment = await deploymentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Deployment '{id}' was not found.");

        return ToDto(deployment, deployment.Application?.Name ?? string.Empty, deployment.Cluster?.Name ?? string.Empty);
    }

    public async Task<DeploymentDto> DeployAsync(CreateDeploymentRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var application = await applicationRepository.GetByIdAsync(request.ApplicationId, includeDeployments: false, cancellationToken)
            ?? throw new NotFoundException($"Application '{request.ApplicationId}' was not found.");

        var cluster = await clusterRepository.GetByIdAsync(request.ClusterId, cancellationToken)
            ?? throw new NotFoundException($"Cluster '{request.ClusterId}' was not found.");

        var targetNamespace = application.Namespace;
        if (KubernetesNaming.IsReservedNamespace(targetNamespace))
        {
            throw new ForbiddenNamespaceException(
                $"Namespace '{targetNamespace}' is a reserved Kubernetes namespace and deployments are blocked.");
        }

        if (!kubernetesOptions.Value.IsNamespaceAllowed(targetNamespace))
        {
            var allowed = string.Join(", ", kubernetesOptions.Value.AllowedNamespaces);
            throw new ForbiddenNamespaceException(
                $"Namespace '{targetNamespace}' is not in the configured allowed namespaces ({allowed}).");
        }

        var imageRepo = string.IsNullOrWhiteSpace(request.ImageRepository)
            ? application.ContainerImage
            : request.ImageRepository.Trim();
        var version = request.Version.Trim();
        var fullImage = KubernetesNaming.ComposeImageReference(imageRepo, version);
        var k8sName = KubernetesNaming.ToDnsLabel(application.Name);
        var replicas = request.Replicas ?? 1;
        var timeoutSeconds = request.TimeoutSeconds ?? Math.Clamp(kubernetesOptions.Value.DeploymentTimeoutSeconds, 10, 600);
        var now = DateTimeOffset.UtcNow;

        var deployment = new Deployment
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            ClusterId = cluster.Id,
            Version = version,
            Image = fullImage,
            Namespace = targetNamespace,
            KubernetesDeploymentName = k8sName,
            ServiceName = k8sName,
            ServicePort = application.ContainerPort,
            Replicas = replicas,
            ReadyReplicas = 0,
            ContainerPort = application.ContainerPort,
            DeploymentTimeoutSeconds = timeoutSeconds,
            Status = DeploymentStatus.InProgress,
            RequestedAt = now,
            CreatedAt = now
        };

        application.Status = ApplicationStatus.Deploying;
        application.UpdatedAt = now;

        await deploymentRepository.AddAsync(deployment, cancellationToken);
        await applicationRepository.UpdateAsync(application, cancellationToken);
        await auditEventRepository.AddAsync(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EventType = "DeploymentRequested",
            EntityType = "Deployment",
            EntityId = deployment.Id,
            Description = $"Initiated deployment '{k8sName}' ({fullImage}) to cluster '{cluster.Name}' namespace '{targetNamespace}' ({replicas} replica(s)).",
            CreatedAt = now
        }, cancellationToken);

        logger.LogInformation(
            "Deploying {DeploymentName} ({Image}) for app {AppName} to cluster {ClusterName}/{Namespace}",
            k8sName, fullImage, application.Name, cluster.Name, targetNamespace);

        var spec = new KubernetesDeploySpec(
            cluster.ContextName,
            targetNamespace,
            k8sName,
            k8sName,
            application.Id.ToString("D"),
            application.Name,
            fullImage,
            version,
            application.ContainerPort,
            replicas,
            timeoutSeconds);

        KubernetesDeployResult result;
        try
        {
            result = await kubernetesDeploymentService.DeployAsync(spec, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Deployment {DeploymentId} failed unexpectedly.", deployment.Id);
            result = new KubernetesDeployResult(
                DeploymentStatus.Failed,
                0,
                k8sName,
                null,
                null,
                ex.Message.Length > 1900 ? ex.Message[..1900] : ex.Message);
        }

        var completedAt = DateTimeOffset.UtcNow;
        deployment.Status = result.Status;
        deployment.ReadyReplicas = result.ReadyReplicas;
        deployment.ServiceName = result.ServiceName ?? deployment.ServiceName;
        deployment.ServicePort = result.ServicePort ?? deployment.ServicePort;
        deployment.ErrorMessage = string.IsNullOrWhiteSpace(result.ErrorMessage)
            ? null
            : result.ErrorMessage.Length > 2000 ? result.ErrorMessage[..2000] : result.ErrorMessage;
        deployment.CompletedAt = completedAt;

        application.Status = result.Status switch
        {
            DeploymentStatus.Succeeded => ApplicationStatus.Deployed,
            DeploymentStatus.TimedOut => ApplicationStatus.Degraded,
            _ => ApplicationStatus.Failed
        };
        application.UpdatedAt = completedAt;

        await deploymentRepository.UpdateAsync(deployment, cancellationToken);
        await applicationRepository.UpdateAsync(application, cancellationToken);
        await auditEventRepository.AddAsync(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EventType = result.Status == DeploymentStatus.Succeeded ? "DeploymentSucceeded" : "DeploymentFailed",
            EntityType = "Deployment",
            EntityId = deployment.Id,
            Description = result.Status == DeploymentStatus.Succeeded
                ? $"Deployment '{k8sName}' ({fullImage}) succeeded with {result.ReadyReplicas}/{replicas} ready replica(s)."
                : $"Deployment '{k8sName}' ({fullImage}) ended with status {result.Status}: {deployment.ErrorMessage}",
            CreatedAt = completedAt
        }, cancellationToken);

        return ToDto(deployment, application.Name, cluster.Name);
    }

    internal static DeploymentDto ToDto(Deployment d, string applicationName, string clusterName) => new(
        d.Id,
        d.ApplicationId,
        applicationName,
        d.ClusterId,
        clusterName,
        d.Version,
        d.Image,
        d.Namespace,
        d.KubernetesDeploymentName,
        d.ServiceName,
        d.ServicePort,
        d.Replicas,
        d.ReadyReplicas,
        d.ContainerPort,
        d.DeploymentTimeoutSeconds,
        d.Status.ToString(),
        d.ErrorMessage,
        d.RequestedAt,
        d.CompletedAt,
        d.CreatedAt);
}
