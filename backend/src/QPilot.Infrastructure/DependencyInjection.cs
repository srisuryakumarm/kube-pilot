using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QPilot.Application.Interfaces;
using QPilot.Application.Options;
using QPilot.Infrastructure.Kubernetes;
using QPilot.Infrastructure.Persistence;

namespace QPilot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<KubernetesOptions>(configuration.GetSection(KubernetesOptions.SectionName));

        var connectionString = configuration.GetConnectionString("QPilotDatabase");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:QPilotDatabase' is required.");
        }

        services.AddDbContext<QPilotDbContext>(options =>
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
