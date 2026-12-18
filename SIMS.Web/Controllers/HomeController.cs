using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

public class HomeController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly IStudentService _studentService;
    private readonly UserManager<AppUser> _userManager;

    public HomeController(
        IDashboardService dashboardService,
        IStudentService studentService,
        UserManager<AppUser> userManager)
    {
        _dashboardService = dashboardService;
        _studentService = studentService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var model = await _dashboardService.GetDashboardDataAsync();
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> QuickAddStudent([Bind(Prefix = "NewStudent")] QuickCreateStudentDto newStudent)
    {
        if (await _studentService.StudentIdExistsAsync(newStudent.StudentId ?? string.Empty))
        {
            ModelState.AddModelError("NewStudent.StudentId", $"Student ID '{newStudent.StudentId}' already exists.");
        }

        if (ModelState.IsValid && newStudent.DepartmentId.HasValue && newStudent.DateOfBirth.HasValue)
        {
            var normalizedId = (newStudent.StudentId ?? string.Empty).Trim().ToUpperInvariant();
            var email = $"{normalizedId.ToLowerInvariant()}@sims.com";

            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                ModelState.AddModelError("NewStudent.StudentId", $"An account with email '{email}' already exists.");
            }
            else
            {
                var parts = newStudent.FullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var firstName = parts.Length > 0 ? parts[0] : newStudent.FullName.Trim();
                var lastName = parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : string.Empty;

                var newUser = new AppUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = firstName,
                    LastName = lastName
                };

                var result = await _userManager.CreateAsync(newUser, $"Sims@{normalizedId}1");
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(newUser, "Student");

                    var createDto = new CreateStudentDto
                    {
                        StudentId = normalizedId,
                        FirstName = firstName,
                        LastName = lastName,
                        Gender = newStudent.Gender,
                        Email = email,
                        DateOfBirth = newStudent.DateOfBirth.Value,
                        DepartmentId = newStudent.DepartmentId.Value,
                        UserId = newUser.Id,
                        Address = "Campus Residence"
                    };

                    await _studentService.CreateStudentAsync(createDto);
                    TempData["SuccessMessage"] = $"Student '{newStudent.FullName.Trim()}' ({normalizedId}) was registered successfully! Default login: {email}";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
        }

        var dashboardModel = await _dashboardService.GetDashboardDataAsync();
        dashboardModel.NewStudent = newStudent;
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", newStudent.DepartmentId);
        TempData["ErrorMessage"] = "Please fix the validation errors in the Add New Student form.";
        return View("Index", dashboardModel);
    }

    public async Task<IActionResult> Search(string? q)
    {
        var query = q?.Trim() ?? string.Empty;
        var results = await _dashboardService.GlobalSearchAsync(query);
        return View(results);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
