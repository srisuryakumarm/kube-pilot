using System.Text.RegularExpressions;

namespace KubePilot.Domain.Rules;

public static partial class KubernetesNaming
{
    public static readonly IReadOnlySet<string> ReservedNamespaces = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "default",
        "kube-system",
        "kube-public",
        "kube-node-lease"
    };

    [GeneratedRegex("^[a-z0-9]([-a-z0-9]*[a-z0-9])?$", RegexOptions.CultureInvariant)]
    private static partial Regex DnsLabelRegex();

    [GeneratedRegex("[^a-z0-9-]+", RegexOptions.CultureInvariant)]
    private static partial Regex InvalidCharsRegex();

    [GeneratedRegex("-{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex RepeatedHyphensRegex();

    public static bool IsValidDnsLabel(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 63)
        {
            return false;
        }

        return DnsLabelRegex().IsMatch(value);
    }

    public static bool IsReservedNamespace(string? ns) =>
        !string.IsNullOrWhiteSpace(ns) && ReservedNamespaces.Contains(ns.Trim());

    public static string ToDnsLabel(string rawName, string fallback = "kube-pilot-app")
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return fallback;
        }

        var normalized = rawName.Trim().ToLowerInvariant();
        normalized = InvalidCharsRegex().Replace(normalized, "-");
        normalized = RepeatedHyphensRegex().Replace(normalized, "-");
        normalized = normalized.Trim('-');

        if (normalized.Length > 63)
        {
            normalized = normalized[..63].TrimEnd('-');
        }

        return string.IsNullOrEmpty(normalized) ? fallback : normalized;
    }

    public static string ComposeImageReference(string repository, string tag)
    {
        var cleanRepo = repository.Trim();
        var cleanTag = tag.Trim();

        if (cleanRepo.Contains('@', StringComparison.Ordinal))
        {
            return cleanRepo;
        }

        // Strip trailing tag only when a colon appears after the last slash (preserves registry:port/image).
        var lastSlash = cleanRepo.LastIndexOf('/');
        var lastColon = cleanRepo.LastIndexOf(':');
        if (lastColon > lastSlash)
        {
            cleanRepo = cleanRepo[..lastColon];
        }

        return $"{cleanRepo}:{cleanTag}";
    }
}
