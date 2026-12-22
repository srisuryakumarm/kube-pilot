using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using QPilot.Application.Interfaces;
using QPilot.Application.Services;
using QPilot.Application.Validators;

namespace QPilot.Application;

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
