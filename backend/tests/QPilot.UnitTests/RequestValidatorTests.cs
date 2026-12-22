using QPilot.Application.DTOs;
using QPilot.Application.Validators;

namespace QPilot.UnitTests;

public sealed class RequestValidatorTests
{
    [Fact]
    public void CreateClusterValidator_AcceptsValidRequest()
    {
        var validator = new CreateClusterRequestValidator();
        var result = validator.Validate(new CreateClusterRequest("Local Docker Desktop", "docker-desktop", "qpilot-dev"));
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "docker-desktop", "qpilot-dev")]
    [InlineData("Local", "", "qpilot-dev")]
    [InlineData("Local", "docker-desktop", "kube-system")]
    [InlineData("Local", "docker-desktop", "default")]
    [InlineData("Local", "docker-desktop", "Invalid_NS")]
    public void CreateClusterValidator_RejectsInvalidRequests(string name, string context, string ns)
    {
        var validator = new CreateClusterRequestValidator();
        var result = validator.Validate(new CreateClusterRequest(name, context, ns));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateApplicationValidator_AcceptsValidRequest()
    {
        var validator = new CreateApplicationRequestValidator();
        var result = validator.Validate(new CreateApplicationRequest(
            Name: "nginx-demo",
            Description: "Sample web workload",
            RepositoryUrl: "https://github.com/srisuryakumarm/kube-pilot",
            ContainerImage: "nginx",
            DefaultImageTag: "alpine",
            ContainerPort: 80,
            ClusterId: Guid.NewGuid(),
            Namespace: "qpilot-dev"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(65536)]
    public void CreateApplicationValidator_RejectsInvalidPorts(int port)
    {
        var validator = new CreateApplicationRequestValidator();
        var result = validator.Validate(new CreateApplicationRequest(
            "nginx-demo", null, null, "nginx", "alpine", port, Guid.NewGuid(), "qpilot-dev"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateApplicationRequest.ContainerPort));
    }

    [Fact]
    public void CreateApplicationValidator_RejectsBadRepositoryUrl()
    {
        var validator = new CreateApplicationRequestValidator();
        var result = validator.Validate(new CreateApplicationRequest(
            "nginx-demo", null, "ftp://example.com/repo", "nginx", "alpine", 80, Guid.NewGuid(), "qpilot-dev"));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0, 120)]
    [InlineData(11, 120)]
    [InlineData(1, 5)]
    [InlineData(1, 999)]
    public void CreateDeploymentValidator_RejectsOutOfRangeReplicasOrTimeout(int replicas, int timeout)
    {
        var validator = new CreateDeploymentRequestValidator();
        var result = validator.Validate(new CreateDeploymentRequest(
            Guid.NewGuid(), Guid.NewGuid(), "nginx", "alpine", replicas, timeout));

        Assert.False(result.IsValid);
    }
}
