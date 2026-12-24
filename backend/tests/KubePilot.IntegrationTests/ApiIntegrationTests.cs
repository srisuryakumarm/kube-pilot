using System.Net;
using System.Net.Http.Json;
using KubePilot.Application.DTOs;

namespace KubePilot.IntegrationTests;

public sealed class ApiIntegrationTests(PostgresApiFixture fixture) : IClassFixture<PostgresApiFixture>
{
    [Fact]
    public async Task HealthAndEndToEndDeploymentFlow_WorksAgainstPostgreSql()
    {
        using var client = fixture.Factory.CreateClient();

        // 1. Health endpoints
        var liveRes = await client.GetAsync("/api/health/live");
        Assert.Equal(HttpStatusCode.OK, liveRes.StatusCode);

        var readyRes = await client.GetAsync("/api/health/ready");
        var readyBody = await readyRes.Content.ReadAsStringAsync();
        Assert.True(readyRes.StatusCode == HttpStatusCode.OK, $"Expected 200 OK from /api/health/ready, got {(int)readyRes.StatusCode}: {readyBody}");

        // 2. Verify schema migration ledger and zero tables in public
        var migrationCount = await fixture.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM pilot.schema_migrations;");
        Assert.Equal(2, migrationCount);

        var publicTables = await fixture.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE';");
        Assert.Equal(0, publicTables);

        // 3. Initial dashboard returns zeros from pilot.fn_get_dashboard_summary()
        var initialDashboard = await client.GetFromJsonAsync<DashboardDto>("/api/dashboard");
        Assert.NotNull(initialDashboard);
        Assert.Equal(0, initialDashboard.Summary.TotalClusters);

        // 4. Register cluster (and verify reserved namespace blocking + conflict detection)
        var forbiddenRes = await client.PostAsJsonAsync(
            "/api/clusters",
            new CreateClusterRequest("Bad", "bad-ctx", "kube-system"));
        Assert.Equal(HttpStatusCode.BadRequest, forbiddenRes.StatusCode); // FluentValidation catches reserved namespace

        var createClusterRes = await client.PostAsJsonAsync(
            "/api/clusters",
            new CreateClusterRequest("Test Cluster", "test-local-ctx", "kube-pilot-dev"));
        Assert.Equal(HttpStatusCode.Created, createClusterRes.StatusCode);
        var cluster = await createClusterRes.Content.ReadFromJsonAsync<ClusterDto>();
        Assert.NotNull(cluster);
        Assert.Equal("Connected", cluster.Status);
        Assert.Equal("v1.36.1-test", cluster.KubernetesVersion);

        var duplicateClusterRes = await client.PostAsJsonAsync(
            "/api/clusters",
            new CreateClusterRequest("Test Cluster", "test-local-ctx", "kube-pilot-dev"));
        Assert.Equal(HttpStatusCode.Conflict, duplicateClusterRes.StatusCode);

        // 5. Health check endpoint persists check timestamp
        var healthRes = await client.GetFromJsonAsync<ClusterHealthResultDto>($"/api/clusters/{cluster.Id}/health");
        Assert.NotNull(healthRes);
        Assert.True(healthRes.IsReachable);
        Assert.True(healthRes.NamespaceExists);

        // 6. Create application
        var createAppRes = await client.PostAsJsonAsync(
            "/api/applications",
            new CreateApplicationRequest(
                "nginx-sample",
                "Integration test nginx workload",
                "https://github.com/srisuryakumarm/kube-pilot",
                "nginx",
                "alpine",
                80,
                cluster.Id,
                "kube-pilot-dev"));
        Assert.Equal(HttpStatusCode.Created, createAppRes.StatusCode);
        var app = await createAppRes.Content.ReadFromJsonAsync<ApplicationDto>();
        Assert.NotNull(app);

        // 7. Execute deployment (fake K8s service, real PostgreSQL persistence)
        var deployRes = await client.PostAsJsonAsync(
            "/api/deployments",
            new CreateDeploymentRequest(app.Id, cluster.Id, "nginx", "alpine", 1, 60));
        Assert.Equal(HttpStatusCode.Created, deployRes.StatusCode);
        var deployment = await deployRes.Content.ReadFromJsonAsync<DeploymentDto>();
        Assert.NotNull(deployment);
        Assert.Equal("Succeeded", deployment.Status);
        Assert.Equal("nginx:alpine", deployment.Image);
        Assert.Equal(1, deployment.ReadyReplicas);

        // 8. Dashboard reflects real persisted database counts
        var updatedDashboard = await client.GetFromJsonAsync<DashboardDto>("/api/dashboard");
        Assert.NotNull(updatedDashboard);
        Assert.Equal(1, updatedDashboard.Summary.TotalClusters);
        Assert.Equal(1, updatedDashboard.Summary.ConnectedClusters);
        Assert.Equal(1, updatedDashboard.Summary.TotalApplications);
        Assert.Equal(1, updatedDashboard.Summary.ActiveDeployments);
        Assert.Equal(0, updatedDashboard.Summary.FailedDeployments);
        Assert.Single(updatedDashboard.RecentDeployments);

        // 9. Verify PostgreSQL routines in pilot schema return consistent data
        var fnOverviewCount = await fixture.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM pilot.fn_get_cluster_overview();");
        Assert.Equal(1, fnOverviewCount);

        var spsTotal = await fixture.ExecuteScalarAsync<long>(
            $"SELECT total_deployments FROM pilot.sps_get_application_deployment_stats('{app.Id}'::uuid);");
        Assert.Equal(1, spsTotal);

        var auditCount = await fixture.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM pilot.audit_events;");
        Assert.True(auditCount >= 5);
    }
}
