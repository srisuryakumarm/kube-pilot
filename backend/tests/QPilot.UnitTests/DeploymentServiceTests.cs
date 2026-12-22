using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using QPilot.Application.DTOs;
using QPilot.Application.Interfaces;
using QPilot.Application.Options;
using QPilot.Application.Services;
using QPilot.Application.Validators;
using QPilot.Domain.Entities;
using QPilot.Domain.Enums;
using QPilot.Domain.Exceptions;
using DomainApplication = QPilot.Domain.Entities.Application;

namespace QPilot.UnitTests;

public sealed class DeploymentServiceTests
{
    private readonly IDeploymentRepository _deploymentRepo = Substitute.For<IDeploymentRepository>();
    private readonly IApplicationRepository _appRepo = Substitute.For<IApplicationRepository>();
    private readonly IClusterRepository _clusterRepo = Substitute.For<IClusterRepository>();
    private readonly IAuditEventRepository _auditRepo = Substitute.For<IAuditEventRepository>();
    private readonly IKubernetesDeploymentService _k8sDeploy = Substitute.For<IKubernetesDeploymentService>();
    private readonly IOptions<KubernetesOptions> _options = Options.Create(new KubernetesOptions
    {
        DefaultNamespace = "qpilot-dev",
        AllowedNamespaces = ["qpilot-dev"],
        DeploymentTimeoutSeconds = 120
    });

    private DeploymentService CreateSut() => new(
        _deploymentRepo,
        _appRepo,
        _clusterRepo,
        _auditRepo,
        _k8sDeploy,
        new CreateDeploymentRequestValidator(),
        _options,
        NullLogger<DeploymentService>.Instance);

    [Fact]
    public async Task DeployAsync_PersistsSucceededStatusAndUpdatesApplication()
    {
        var clusterId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        var cluster = new Cluster { Id = clusterId, Name = "Local", ContextName = "docker-desktop", DefaultNamespace = "qpilot-dev" };
        var app = new DomainApplication
        {
            Id = appId,
            Name = "Nginx Demo",
            ContainerImage = "nginx",
            DefaultImageTag = "alpine",
            ContainerPort = 80,
            ClusterId = clusterId,
            Namespace = "qpilot-dev",
            Status = ApplicationStatus.Draft
        };

        _appRepo.GetByIdAsync(appId, false, Arg.Any<CancellationToken>()).Returns(app);
        _clusterRepo.GetByIdAsync(clusterId, Arg.Any<CancellationToken>()).Returns(cluster);
        _k8sDeploy.DeployAsync(Arg.Any<KubernetesDeploySpec>(), Arg.Any<CancellationToken>())
            .Returns(new KubernetesDeployResult(DeploymentStatus.Succeeded, 2, "nginx-demo", "nginx-demo", 80, null));

        var result = await CreateSut().DeployAsync(
            new CreateDeploymentRequest(appId, clusterId, null, "alpine", 2, 90),
            CancellationToken.None);

        Assert.Equal("Succeeded", result.Status);
        Assert.Equal("nginx:alpine", result.Image);
        Assert.Equal("nginx-demo", result.KubernetesDeploymentName);
        Assert.Equal(2, result.ReadyReplicas);
        Assert.Equal(ApplicationStatus.Deployed, app.Status);
        Assert.NotNull(result.CompletedAt);

        await _k8sDeploy.Received(1).DeployAsync(
            Arg.Is<KubernetesDeploySpec>(s =>
                s.ContextName == "docker-desktop"
                && s.Namespace == "qpilot-dev"
                && s.Image == "nginx:alpine"
                && s.Replicas == 2
                && s.TimeoutSeconds == 90),
            Arg.Any<CancellationToken>());
        await _auditRepo.Received(2).AddAsync(Arg.Any<AuditEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeployAsync_MarksDeploymentFailed_WhenKubernetesThrowsUnexpectedly()
    {
        var clusterId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        var app = new DomainApplication { Id = appId, Name = "broken", ContainerImage = "nginx", DefaultImageTag = "bad", ContainerPort = 80, ClusterId = clusterId, Namespace = "qpilot-dev" };
        var cluster = new Cluster { Id = clusterId, Name = "Local", ContextName = "docker-desktop", DefaultNamespace = "qpilot-dev" };

        _appRepo.GetByIdAsync(appId, false, Arg.Any<CancellationToken>()).Returns(app);
        _clusterRepo.GetByIdAsync(clusterId, Arg.Any<CancellationToken>()).Returns(cluster);
        _k8sDeploy.DeployAsync(Arg.Any<KubernetesDeploySpec>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("API server unreachable"));

        var result = await CreateSut().DeployAsync(
            new CreateDeploymentRequest(appId, clusterId, null, "bad", 1, 60),
            CancellationToken.None);

        Assert.Equal("Failed", result.Status);
        Assert.Equal("API server unreachable", result.ErrorMessage);
        Assert.Equal(ApplicationStatus.Failed, app.Status);
    }

    [Fact]
    public async Task DeployAsync_BlocksReservedNamespace_BeforeCallingKubernetes()
    {
        var clusterId = Guid.NewGuid();
        var appId = Guid.NewGuid();
        var app = new DomainApplication { Id = appId, Name = "sys", ContainerImage = "nginx", DefaultImageTag = "alpine", ContainerPort = 80, ClusterId = clusterId, Namespace = "kube-system" };
        var cluster = new Cluster { Id = clusterId, Name = "Local", ContextName = "docker-desktop", DefaultNamespace = "qpilot-dev" };

        _appRepo.GetByIdAsync(appId, false, Arg.Any<CancellationToken>()).Returns(app);
        _clusterRepo.GetByIdAsync(clusterId, Arg.Any<CancellationToken>()).Returns(cluster);

        await Assert.ThrowsAsync<ForbiddenNamespaceException>(() =>
            CreateSut().DeployAsync(new CreateDeploymentRequest(appId, clusterId, null, "alpine", 1, 60), CancellationToken.None));

        await _k8sDeploy.DidNotReceiveWithAnyArgs().DeployAsync(default!, default);
    }
}
