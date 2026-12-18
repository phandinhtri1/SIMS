using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Interfaces;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class SettingsController : Controller
{
    private readonly IDashboardService _dashboardService;

    public SettingsController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index()
    {
        var semesters = await _dashboardService.GetSemestersAsync();
        return View(semesters);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActiveSemester(Guid semesterId)
    {
        var success = await _dashboardService.SetActiveSemesterAsync(semesterId);
        if (success)
        {
            TempData["SuccessMessage"] = "Active academic semester updated successfully!";
        }
        else
        {
            TempData["ErrorMessage"] = "Unable to update active semester.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSemester(string name, DateTime startDate, DateTime endDate, bool setActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Semester name is required.";
            return RedirectToAction(nameof(Index));
        }

        if (endDate <= startDate)
        {
            TempData["ErrorMessage"] = "End date must be after start date.";
            return RedirectToAction(nameof(Index));
        }

        var success = await _dashboardService.CreateSemesterAsync(name, startDate, endDate, setActive);
        if (success)
        {
            TempData["SuccessMessage"] = $"Semester '{name.Trim()}' created successfully!";
        }
        else
        {
            TempData["ErrorMessage"] = "Unable to create semester.";
        }

        return RedirectToAction(nameof(Index));
    }
}
