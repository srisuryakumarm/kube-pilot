namespace KubePilot.Application.DTOs;

public sealed record ClusterDto(
    Guid Id,
    string Name,
    string ContextName,
    string? ApiServerEndpoint,
    string? KubernetesVersion,
    string DefaultNamespace,
    string Status,
    DateTimeOffset? LastHealthCheckAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int ApplicationCount);

public sealed record CreateClusterRequest(
    string Name,
    string ContextName,
    string? DefaultNamespace);

public sealed record UpdateClusterRequest(
    string Name,
    string ContextName,
    string? DefaultNamespace);

public sealed record ClusterHealthResultDto(
    Guid ClusterId,
    string ContextName,
    string Status,
    bool IsReachable,
    bool NamespaceExists,
    string TargetNamespace,
    string? KubernetesVersion,
    string? ApiServerEndpoint,
    string? Message,
    DateTimeOffset CheckedAt);

public sealed record AvailableClusterContextDto(
    string ContextName,
    string? ApiServerEndpoint,
    bool IsCurrentContext,
    bool AlreadyRegistered);
