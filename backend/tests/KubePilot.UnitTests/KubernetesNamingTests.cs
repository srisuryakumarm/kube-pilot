using KubePilot.Domain.Rules;

namespace KubePilot.UnitTests;

public sealed class KubernetesNamingTests
{
    [Theory]
    [InlineData("kube-pilot-dev", true)]
    [InlineData("nginx-demo-1", true)]
    [InlineData("a", true)]
    [InlineData("", false)]
    [InlineData("UPPERCASE", false)]
    [InlineData("-leading-dash", false)]
    [InlineData("trailing-dash-", false)]
    [InlineData("has_underscore", false)]
    public void IsValidDnsLabel_ReturnsExpectedResult(string input, bool expected)
    {
        Assert.Equal(expected, KubernetesNaming.IsValidDnsLabel(input));
    }

    [Fact]
    public void IsValidDnsLabel_RejectsOver63Characters()
    {
        var tooLong = new string('a', 64);
        Assert.False(KubernetesNaming.IsValidDnsLabel(tooLong));
    }

    [Theory]
    [InlineData("default", true)]
    [InlineData("kube-system", true)]
    [InlineData("kube-public", true)]
    [InlineData("kube-node-lease", true)]
    [InlineData("KUBE-SYSTEM", true)]
    [InlineData("kube-pilot-dev", false)]
    public void IsReservedNamespace_DetectsSystemNamespaces(string ns, bool expected)
    {
        Assert.Equal(expected, KubernetesNaming.IsReservedNamespace(ns));
    }

    [Theory]
    [InlineData("Nginx Demo App!", "nginx-demo-app")]
    [InlineData("  API___Service  ", "api-service")]
    [InlineData("!!!", "kube-pilot-app")]
    public void ToDnsLabel_NormalizesNames(string raw, string expected)
    {
        Assert.Equal(expected, KubernetesNaming.ToDnsLabel(raw));
    }

    [Theory]
    [InlineData("nginx", "alpine", "nginx:alpine")]
    [InlineData("nginx:1.25", "alpine", "nginx:alpine")]
    [InlineData("localhost:5000/team/api", "1.2.3", "localhost:5000/team/api:1.2.3")]
    [InlineData("localhost:5000/team/api:old", "1.2.3", "localhost:5000/team/api:1.2.3")]
    [InlineData("ghcr.io/org/app@sha256:abcdef", "ignored", "ghcr.io/org/app@sha256:abcdef")]
    public void ComposeImageReference_HandlesTagsPortsAndDigests(string repo, string tag, string expected)
    {
        Assert.Equal(expected, KubernetesNaming.ComposeImageReference(repo, tag));
    }
}
