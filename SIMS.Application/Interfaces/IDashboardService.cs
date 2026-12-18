using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardViewModelDto> GetDashboardDataAsync();
    Task<ReportsViewModelDto> GetReportsDataAsync();
    Task<GlobalSearchResultDto> GlobalSearchAsync(string query);
    Task<IEnumerable<Semester>> GetSemestersAsync();
    Task<bool> SetActiveSemesterAsync(Guid semesterId);
    Task<bool> CreateSemesterAsync(string name, DateTime startDate, DateTime endDate, bool setActive);
}
