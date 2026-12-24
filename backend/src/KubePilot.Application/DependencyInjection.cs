using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using KubePilot.Application.Interfaces;
using KubePilot.Application.Services;
using KubePilot.Application.Validators;

namespace KubePilot.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateClusterRequestValidator>();
        services.AddScoped<IClusterService, ClusterService>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<IDeploymentService, DeploymentService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
