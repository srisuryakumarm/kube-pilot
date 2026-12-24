using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using KubePilot.Application.DTOs;
using KubePilot.Application.Interfaces;
using KubePilot.Application.Options;
using KubePilot.Application.Services;
using KubePilot.Application.Validators;
using KubePilot.Domain.Entities;
using KubePilot.Domain.Exceptions;
using DomainApplication = KubePilot.Domain.Entities.Application;

namespace KubePilot.UnitTests;

public sealed class ApplicationServiceTests
{
    private readonly IApplicationRepository _appRepo = Substitute.For<IApplicationRepository>();
    private readonly IClusterRepository _clusterRepo = Substitute.For<IClusterRepository>();
    private readonly IAuditEventRepository _auditRepo = Substitute.For<IAuditEventRepository>();
    private readonly IOptions<KubernetesOptions> _options = Options.Create(new KubernetesOptions
    {
        DefaultNamespace = "kube-pilot-dev",
        AllowedNamespaces = ["kube-pilot-dev"]
    });

    private ApplicationService CreateSut() => new(
        _appRepo,
        _clusterRepo,
        _auditRepo,
        new CreateApplicationRequestValidator(),
        new UpdateApplicationRequestValidator(),
        _options,
        NullLogger<ApplicationService>.Instance);

    [Fact]
    public async Task CreateAsync_PersistsApplicationAndAuditEvent()
    {
        var clusterId = Guid.NewGuid();
        _clusterRepo.GetByIdAsync(clusterId, Arg.Any<CancellationToken>())
            .Returns(new Cluster { Id = clusterId, Name = "Dev", DefaultNamespace = "kube-pilot-dev" });
        _appRepo.ExistsAsync(clusterId, "kube-pilot-dev", "nginx-demo", null, Arg.Any<CancellationToken>())
            .Returns(false);

        var created = await CreateSut().CreateAsync(
            new CreateApplicationRequest("nginx-demo", "Demo app", null, "nginx", "alpine", 80, clusterId, null),
            CancellationToken.None);

        Assert.Equal("nginx-demo", created.Name);
        Assert.Equal("kube-pilot-dev", created.Namespace);
        Assert.Equal("Draft", created.Status);
        await _appRepo.Received(1).AddAsync(Arg.Any<DomainApplication>(), Arg.Any<CancellationToken>());
        await _auditRepo.Received(1).AddAsync(Arg.Is<AuditEvent>(a => a.EventType == "ApplicationCreated"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_ThrowsNotFound_WhenClusterMissing()
    {
        var clusterId = Guid.NewGuid();
        _clusterRepo.GetByIdAsync(clusterId, Arg.Any<CancellationToken>()).Returns((Cluster?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateSut().CreateAsync(
                new CreateApplicationRequest("nginx-demo", null, null, "nginx", "alpine", 80, clusterId, "kube-pilot-dev"),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_ThrowsConflict_WhenDuplicateApplicationExists()
    {
        var clusterId = Guid.NewGuid();
        _clusterRepo.GetByIdAsync(clusterId, Arg.Any<CancellationToken>())
            .Returns(new Cluster { Id = clusterId, Name = "Dev", DefaultNamespace = "kube-pilot-dev" });
        _appRepo.ExistsAsync(clusterId, "kube-pilot-dev", "nginx-demo", null, Arg.Any<CancellationToken>())
            .Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().CreateAsync(
                new CreateApplicationRequest("nginx-demo", null, null, "nginx", "alpine", 80, clusterId, "kube-pilot-dev"),
                CancellationToken.None));
    }
}
