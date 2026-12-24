using KubePilot.Application.Interfaces;

namespace KubePilot.Infrastructure.Kubernetes;

public sealed class KubernetesClusterService(IKubernetesClientFactory clientFactory) : IKubernetesClusterService
{
    public IReadOnlyList<KubernetesContextInfo> GetAvailableContexts()
    {
        var kubeConfig = clientFactory.LoadKubeConfig();
        if (kubeConfig is null || kubeConfig.Contexts is null || !kubeConfig.Contexts.Any())
        {
            return [];
        }

        var clusterMap = (kubeConfig.Clusters ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.Name))
            .ToDictionary(
                c => c.Name,
                c => c.ClusterEndpoint?.Server,
                StringComparer.Ordinal);

        return kubeConfig.Contexts
            .Where(ctx => !string.IsNullOrWhiteSpace(ctx.Name))
            .Select(ctx =>
            {
                string? endpoint = null;
                if (!string.IsNullOrWhiteSpace(ctx.ContextDetails?.Cluster))
                {
                    clusterMap.TryGetValue(ctx.ContextDetails.Cluster, out endpoint);
                }

                // Never expose client certificates, keys, tokens, or authinfo payloads.
                return new KubernetesContextInfo(
                    ctx.Name,
                    endpoint,
                    string.Equals(ctx.Name, kubeConfig.CurrentContext, StringComparison.Ordinal));
            })
            .OrderByDescending(c => c.IsCurrentContext)
            .ThenBy(c => c.ContextName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public KubernetesContextInfo? FindContext(string contextName) =>
        GetAvailableContexts()
            .FirstOrDefault(c => string.Equals(c.ContextName, contextName, StringComparison.Ordinal));
}
