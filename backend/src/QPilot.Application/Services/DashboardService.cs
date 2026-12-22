using QPilot.Application.DTOs;
using QPilot.Application.Interfaces;

namespace QPilot.Application.Services;

public sealed class DashboardService(IDashboardQueryRepository dashboardQueryRepository) : IDashboardService
{
    public Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken) =>
        dashboardQueryRepository.GetDashboardAsync(cancellationToken);
}
