using SmartDesk.Application.DTOs;

namespace SmartDesk.Application.Interfaces;

public interface IReportService
{
    Task<DashboardResponse> GetDashboardAsync();
}
