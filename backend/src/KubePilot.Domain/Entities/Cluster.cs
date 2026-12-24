using KubePilot.Domain.Enums;

namespace KubePilot.Domain.Entities;

public sealed class Cluster
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContextName { get; set; } = string.Empty;
    public string? ApiServerEndpoint { get; set; }
    public string? KubernetesVersion { get; set; }
    public string DefaultNamespace { get; set; } = "kube-pilot-dev";
    public ClusterStatus Status { get; set; } = ClusterStatus.Unknown;
    public DateTimeOffset? LastHealthCheckAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<Application> Applications { get; set; } = [];
    public ICollection<Deployment> Deployments { get; set; } = [];
}
