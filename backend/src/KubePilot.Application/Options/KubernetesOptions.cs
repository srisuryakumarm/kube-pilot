namespace KubePilot.Application.Options;

public sealed class KubernetesOptions
{
    public const string SectionName = "Kubernetes";

    public bool UseInClusterConfig { get; set; }
    public string? KubeConfigPath { get; set; }
    public string DefaultContext { get; set; } = "docker-desktop";
    public string DefaultNamespace { get; set; } = "kube-pilot-dev";
    public string[] AllowedNamespaces { get; set; } = ["kube-pilot-dev"];
    public int DeploymentTimeoutSeconds { get; set; } = 120;

    public bool IsNamespaceAllowed(string ns) =>
        !string.IsNullOrWhiteSpace(ns)
        && AllowedNamespaces.Any(a => string.Equals(a.Trim(), ns.Trim(), StringComparison.OrdinalIgnoreCase));
}
