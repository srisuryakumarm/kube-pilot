namespace KubePilot.Application.DTOs;

public sealed record DeploymentDto(
    Guid Id,
    Guid ApplicationId,
    string ApplicationName,
    Guid ClusterId,
    string ClusterName,
    string Version,
    string Image,
    string Namespace,
    string KubernetesDeploymentName,
    string? ServiceName,
    int? ServicePort,
    int Replicas,
    int ReadyReplicas,
    int ContainerPort,
    int DeploymentTimeoutSeconds,
    string Status,
    string? ErrorMessage,
    DateTimeOffset RequestedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset CreatedAt);

public sealed record CreateDeploymentRequest(
    Guid ApplicationId,
    Guid ClusterId,
    string? ImageRepository,
    string Version,
    int? Replicas,
    int? TimeoutSeconds);
