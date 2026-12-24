using KubePilot.Domain.Enums;

namespace KubePilot.Domain.Entities;

public sealed class Application
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? RepositoryUrl { get; set; }
    public string ContainerImage { get; set; } = string.Empty;
    public string DefaultImageTag { get; set; } = "latest";
    public int ContainerPort { get; set; } = 80;
    public Guid ClusterId { get; set; }
    public string Namespace { get; set; } = "kube-pilot-dev";
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Draft;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Cluster? Cluster { get; set; }
    public ICollection<Deployment> Deployments { get; set; } = [];
}
