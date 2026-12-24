namespace KubePilot.Application.DTOs;

public sealed record ApplicationDto(
    Guid Id,
    string Name,
    string? Description,
    string? RepositoryUrl,
    string ContainerImage,
    string DefaultImageTag,
    int ContainerPort,
    Guid ClusterId,
    string ClusterName,
    string Namespace,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int DeploymentCount);

public sealed record ApplicationDetailDto(
    Guid Id,
    string Name,
    string? Description,
    string? RepositoryUrl,
    string ContainerImage,
    string DefaultImageTag,
    int ContainerPort,
    Guid ClusterId,
    string ClusterName,
    string Namespace,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<DeploymentDto> Deployments);

public sealed record CreateApplicationRequest(
    string Name,
    string? Description,
    string? RepositoryUrl,
    string ContainerImage,
    string DefaultImageTag,
    int ContainerPort,
    Guid ClusterId,
    string? Namespace);

public sealed record UpdateApplicationRequest(
    string Name,
    string? Description,
    string? RepositoryUrl,
    string ContainerImage,
    string DefaultImageTag,
    int ContainerPort,
    Guid ClusterId,
    string? Namespace);
