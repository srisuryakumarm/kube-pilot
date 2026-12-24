using k8s;
using k8s.KubeConfigModels;
using Microsoft.Extensions.Options;
using KubePilot.Application.Options;

namespace KubePilot.Infrastructure.Kubernetes;

public interface IKubernetesClientFactory
{
    string? ResolveKubeConfigPath();
    K8SConfiguration? LoadKubeConfig();
    IKubernetes CreateClient(string contextName);
}

public sealed class KubernetesClientFactory(IOptions<KubernetesOptions> options) : IKubernetesClientFactory
{
    public string? ResolveKubeConfigPath()
    {
        var configured = options.Value.KubeConfigPath;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.GetFullPath(configured.Trim());
        }

        var envPath = Environment.GetEnvironmentVariable("KUBECONFIG");
        if (!string.IsNullOrWhiteSpace(envPath))
        {
            // KUBECONFIG can contain multiple paths separated by the OS path separator; use the first existing file.
            var candidates = envPath.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(homeDir))
        {
            var defaultPath = Path.Combine(homeDir, ".kube", "config");
            if (File.Exists(defaultPath))
            {
                return defaultPath;
            }
        }

        return null;
    }

    public K8SConfiguration? LoadKubeConfig()
    {
        if (options.Value.UseInClusterConfig)
        {
            return null;
        }

        var path = ResolveKubeConfigPath();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        return KubernetesClientConfiguration.LoadKubeConfig(path);
    }

    public IKubernetes CreateClient(string contextName)
    {
        if (options.Value.UseInClusterConfig)
        {
            return new k8s.Kubernetes(KubernetesClientConfiguration.InClusterConfig());
        }

        var kubeConfig = LoadKubeConfig()
            ?? throw new InvalidOperationException(
                "No kubeconfig file found. Configure Kubernetes:KubeConfigPath, set KUBECONFIG, or run on a host with ~/.kube/config.");

        // Build configuration strictly for the explicitly requested context without altering the active kubeconfig context.
        var config = KubernetesClientConfiguration.BuildConfigFromConfigObject(
            kubeConfig,
            currentContext: contextName);

        return new k8s.Kubernetes(config);
    }
}
