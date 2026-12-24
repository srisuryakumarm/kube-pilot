using KubePilot.Domain.Enums;

namespace KubePilot.Domain.Entities;

public sealed class Deployment
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public Guid ClusterId { get; set; }
    public string Version { get; set; } = string.Empty;
    public string Image { get; set; } = string.Empty;
    public string Namespace { get; set; } = string.Empty;
    public string KubernetesDeploymentName { get; set; } = string.Empty;
    public DeploymentStatus Status { get; set; } = DeploymentStatus.Pending;
    public int Replicas { get; set; } = 1;
    public int ReadyReplicas { get; set; }
    public int ContainerPort { get; set; } = 80;
    public string? ServiceName { get; set; }
    public int? ServicePort { get; set; }
    public int DeploymentTimeoutSeconds { get; set; } = 120;
    public string? ErrorMessage { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Application? Application { get; set; }
    public Cluster? Cluster { get; set; }
}
