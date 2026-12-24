using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using KubePilot.Application.DTOs;
using KubePilot.Application.Interfaces;
using KubePilot.Application.Options;
using KubePilot.Application.Services;
using KubePilot.Application.Validators;
using KubePilot.Domain.Entities;
using KubePilot.Domain.Enums;
using KubePilot.Domain.Exceptions;

namespace KubePilot.UnitTests;

public sealed class ClusterServiceTests
{
    private readonly IClusterRepository _clusterRepo = Substitute.For<IClusterRepository>();
    private readonly IAuditEventRepository _auditRepo = Substitute.For<IAuditEventRepository>();
    private readonly IKubernetesClusterService _k8sCluster = Substitute.For<IKubernetesClusterService>();
    private readonly IKubernetesHealthService _k8sHealth = Substitute.For<IKubernetesHealthService>();
    private readonly IOptions<KubernetesOptions> _options = Options.Create(new KubernetesOptions
    {
        DefaultNamespace = "kube-pilot-dev",
        AllowedNamespaces = ["kube-pilot-dev"]
    });

    private ClusterService CreateSut() => new(
        _clusterRepo,
        _auditRepo,
        _k8sCluster,
        _k8sHealth,
        new CreateClusterRequestValidator(),
        new UpdateClusterRequestValidator(),
        _options,
        NullLogger<ClusterService>.Instance);

    [Fact]
    public async Task CreateAsync_RegistersClusterAndRecordsAuditEvent()
    {
        _clusterRepo.ExistsByNameAsync("Local K8s", null, Arg.Any<CancellationToken>()).Returns(false);
        _clusterRepo.ExistsByContextNameAsync("docker-desktop", null, Arg.Any<CancellationToken>()).Returns(false);
        _k8sCluster.FindContext("docker-desktop").Returns(new KubernetesContextInfo("docker-desktop", "https://127.0.0.1:6443", true));
        _k8sHealth.CheckConnectivityAsync("docker-desktop", "kube-pilot-dev", Arg.Any<CancellationToken>())
            .Returns(new KubernetesClusterHealth(true, true, ClusterStatus.Connected, "v1.36.1", "https://127.0.0.1:6443", "OK"));

        var result = await CreateSut().CreateAsync(
            new CreateClusterRequest("Local K8s", "docker-desktop", "kube-pilot-dev"),
            CancellationToken.None);

        Assert.Equal("Local K8s", result.Name);
        Assert.Equal("Connected", result.Status);
        Assert.Equal("v1.36.1", result.KubernetesVersion);
        await _clusterRepo.Received(1).AddAsync(Arg.Any<Cluster>(), Arg.Any<CancellationToken>());
        await _auditRepo.Received(1).AddAsync(Arg.Is<AuditEvent>(a => a.EventType == "ClusterRegistered"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_ThrowsConflict_WhenContextAlreadyExists()
    {
        _clusterRepo.ExistsByNameAsync("Local K8s", null, Arg.Any<CancellationToken>()).Returns(false);
        _clusterRepo.ExistsByContextNameAsync("docker-desktop", null, Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().CreateAsync(new CreateClusterRequest("Local K8s", "docker-desktop", "kube-pilot-dev"), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_ThrowsForbidden_WhenNamespaceNotAllowed()
    {
        await Assert.ThrowsAsync<ForbiddenNamespaceException>(() =>
            CreateSut().CreateAsync(new CreateClusterRequest("Prod", "prod-ctx", "other-ns"), CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsNotFound_WhenMissing()
    {
        var id = Guid.NewGuid();
        _clusterRepo.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((Cluster?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateSut().GetByIdAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task GetAvailableContextsAsync_MarksAlreadyRegisteredContexts()
    {
        _clusterRepo.GetAllAsync(Arg.Any<CancellationToken>()).Returns([
            new Cluster { Id = Guid.NewGuid(), Name = "Dev", ContextName = "docker-desktop" }
        ]);
        _k8sCluster.GetAvailableContexts().Returns([
            new KubernetesContextInfo("docker-desktop", "https://127.0.0.1:6443", true),
            new KubernetesContextInfo("kind-local", "https://127.0.0.1:54443", false)
        ]);

        var contexts = await CreateSut().GetAvailableContextsAsync(CancellationToken.None);

        Assert.Equal(2, contexts.Count);
        Assert.True(contexts.Single(c => c.ContextName == "docker-desktop").AlreadyRegistered);
        Assert.False(contexts.Single(c => c.ContextName == "kind-local").AlreadyRegistered);
    }
}
