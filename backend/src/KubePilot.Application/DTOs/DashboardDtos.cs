namespace KubePilot.Application.DTOs;

public sealed record DashboardSummaryDto(
    long TotalClusters,
    long ConnectedClusters,
    long TotalApplications,
    long ActiveDeployments,
    long FailedDeployments);

public sealed record RecentDeploymentDto(
    Guid Id,
    Guid ApplicationId,
    string ApplicationName,
    Guid ClusterId,
    string ClusterName,
    string Version,
    string Image,
    string Namespace,
    string Status,
    int Replicas,
    int ReadyReplicas,
    DateTimeOffset RequestedAt,
    DateTimeOffset? CompletedAt);

public sealed record ClusterHealthOverviewDto(
    Guid Id,
    string Name,
    string ContextName,
    string DefaultNamespace,
    string Status,
    string? KubernetesVersion,
    DateTimeOffset? LastHealthCheckAt,
    int ApplicationCount,
    int FailedDeploymentCount);

public sealed record ApplicationStatusOverviewDto(
    Guid Id,
    string Name,
    string ClusterName,
    string Namespace,
    string ContainerImage,
    string DefaultImageTag,
    string Status,
    string? LatestDeploymentStatus,
    DateTimeOffset? LastDeployedAt);

public sealed record DashboardDto(
    DashboardSummaryDto Summary,
    IReadOnlyList<ClusterHealthOverviewDto> Clusters,
    IReadOnlyList<ApplicationStatusOverviewDto> Applications,
    IReadOnlyList<RecentDeploymentDto> RecentDeployments);
