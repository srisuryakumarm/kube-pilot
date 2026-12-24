using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using NSubstitute;
using KubePilot.Application.Interfaces;
using KubePilot.Domain.Enums;
using Testcontainers.PostgreSql;

namespace KubePilot.IntegrationTests;

public sealed class PostgresApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine")
        .WithDatabase("kubepilot")
        .WithUsername("kubepilot_admin")
        .WithPassword("integration_test_pw_only")
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = default!;
    public string ConnectionString => $"{_postgres.GetConnectionString()};Search Path=pilot";

    public IKubernetesClusterService MockClusterService { get; } = Substitute.For<IKubernetesClusterService>();
    public IKubernetesHealthService MockHealthService { get; } = Substitute.For<IKubernetesHealthService>();
    public IKubernetesDeploymentService MockDeploymentService { get; } = Substitute.For<IKubernetesDeploymentService>();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var sqlPath = FindRepositoryFile("scripts.sql");
        var sqlContent = await File.ReadAllTextAsync(sqlPath);

        // Execute generated scripts.sql twice against the ephemeral database to verify idempotency.
        await ExecuteSqlAsync(sqlContent);
        await ExecuteSqlAsync(sqlContent);

        MockClusterService.GetAvailableContexts().Returns([
            new KubernetesContextInfo("test-local-ctx", "https://127.0.0.1:16443", true)
        ]);
        MockClusterService.FindContext("test-local-ctx").Returns(
            new KubernetesContextInfo("test-local-ctx", "https://127.0.0.1:16443", true));

        MockHealthService.CheckConnectivityAsync("test-local-ctx", "kube-pilot-dev", Arg.Any<CancellationToken>())
            .Returns(new KubernetesClusterHealth(
                true, true, ClusterStatus.Connected, "v1.36.1-test", "https://127.0.0.1:16443", "Connected (test fake)"));

        MockDeploymentService.DeployAsync(Arg.Any<KubernetesDeploySpec>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var spec = callInfo.Arg<KubernetesDeploySpec>();
                return new KubernetesDeployResult(
                    DeploymentStatus.Succeeded,
                    spec.Replicas,
                    spec.DeploymentName,
                    spec.ServiceName,
                    spec.ContainerPort,
                    null);
            });

        Factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("ConnectionStrings:KubePilotDatabase", ConnectionString);
                builder.UseSetting("Kubernetes:UseInClusterConfig", "false");
                builder.UseSetting("Kubernetes:DefaultContext", "test-local-ctx");
                builder.UseSetting("Kubernetes:DefaultNamespace", "kube-pilot-dev");
                builder.UseSetting("Kubernetes:AllowedNamespaces:0", "kube-pilot-dev");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IKubernetesClusterService>();
                    services.RemoveAll<IKubernetesHealthService>();
                    services.RemoveAll<IKubernetesDeploymentService>();
                    services.AddSingleton(MockClusterService);
                    services.AddScoped(_ => MockHealthService);
                    services.AddScoped(_ => MockDeploymentService);
                });
            });
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }

    public async Task<T> ExecuteScalarAsync<T>(string sql)
    {
        await using var conn = new NpgsqlConnection(_postgres.GetConnectionString());
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        var result = await cmd.ExecuteScalarAsync();
        return (T)Convert.ChangeType(result!, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }

    private async Task ExecuteSqlAsync(string sql)
    {
        await using var conn = new NpgsqlConnection(_postgres.GetConnectionString());
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static string FindRepositoryFile(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        throw new FileNotFoundException($"Could not locate '{fileName}' walking up from {AppContext.BaseDirectory}");
    }
}
