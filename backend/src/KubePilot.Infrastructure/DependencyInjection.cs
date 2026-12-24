using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using KubePilot.Application.Interfaces;
using KubePilot.Application.Options;
using KubePilot.Infrastructure.Kubernetes;
using KubePilot.Infrastructure.Persistence;

namespace KubePilot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<KubernetesOptions>(configuration.GetSection(KubernetesOptions.SectionName));

        var connectionString = configuration.GetConnectionString("KubePilotDatabase");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:KubePilotDatabase' is required.");
        }

        services.AddDbContext<KubePilotDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
            }));

        services.AddScoped<IClusterRepository, ClusterRepository>();
        services.AddScoped<IApplicationRepository, ApplicationRepository>();
        services.AddScoped<IDeploymentRepository, DeploymentRepository>();
        services.AddScoped<IAuditEventRepository, AuditEventRepository>();
        services.AddScoped<IDashboardQueryRepository, DashboardQueryRepository>();
        services.AddScoped<IDatabaseHealthProbe, DatabaseHealthProbe>();

        services.AddSingleton<IKubernetesClientFactory, KubernetesClientFactory>();
        services.AddSingleton<IKubernetesClusterService, KubernetesClusterService>();
        services.AddScoped<IKubernetesHealthService, KubernetesHealthService>();
        services.AddScoped<IKubernetesDeploymentService, KubernetesDeploymentService>();

        return services;
    }
}
