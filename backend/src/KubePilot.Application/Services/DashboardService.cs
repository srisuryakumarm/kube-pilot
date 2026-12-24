using KubePilot.Application.DTOs;
using KubePilot.Application.Interfaces;

namespace KubePilot.Application.Services;

public sealed class DashboardService(IDashboardQueryRepository dashboardQueryRepository) : IDashboardService
{
    public Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken) =>
        dashboardQueryRepository.GetDashboardAsync(cancellationToken);
}
