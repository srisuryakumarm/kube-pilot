using KubePilot.Domain.Enums;

namespace KubePilot.Application.Interfaces;

public sealed record KubernetesContextInfo(
    string ContextName,
    string? ApiServerEndpoint,
    bool IsCurrentContext);

public sealed record KubernetesClusterHealth(
    bool IsReachable,
    bool NamespaceExists,
    ClusterStatus Status,
    string? KubernetesVersion,
    string? ApiServerEndpoint,
    string Message);

public sealed record KubernetesDeploySpec(
    string ContextName,
    string Namespace,
    string DeploymentName,
    string ServiceName,
    string ApplicationId,
    string ApplicationName,
    string Image,
    string Version,
    int ContainerPort,
    int Replicas,
    int TimeoutSeconds);

public sealed record KubernetesDeployResult(
    DeploymentStatus Status,
    int ReadyReplicas,
    string DeploymentName,
    string? ServiceName,
    int? ServicePort,
    string? ErrorMessage);

public interface IKubernetesClusterService
{
    IReadOnlyList<KubernetesContextInfo> GetAvailableContexts();
    KubernetesContextInfo? FindContext(string contextName);
}

public interface IKubernetesHealthService
{
    Task<KubernetesClusterHealth> CheckConnectivityAsync(
        string contextName,
        string targetNamespace,
        CancellationToken cancellationToken);
}

public interface IKubernetesDeploymentService
{
    Task<KubernetesDeployResult> DeployAsync(
        KubernetesDeploySpec spec,
        CancellationToken cancellationToken);
}
