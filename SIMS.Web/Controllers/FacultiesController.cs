using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class FacultiesController : Controller
{
    private readonly IFacultyService _facultyService;
    private readonly UserManager<AppUser> _userManager;

    public FacultiesController(IFacultyService facultyService, UserManager<AppUser> userManager)
    {
        _facultyService = facultyService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? searchTerm, Guid? departmentId)
    {
        var faculties = await _facultyService.GetAllFacultiesAsync(searchTerm, departmentId);
        ViewBag.Departments = new SelectList(await _facultyService.GetDepartmentsAsync(), "Id", "Name", departmentId);
        ViewBag.SearchTerm = searchTerm;
        ViewBag.SelectedDepartmentId = departmentId;
        return View(faculties);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var details = await _facultyService.GetFacultyDetailsAsync(id);
        if (details == null) return NotFound();
        return View(details);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Departments = new SelectList(await _facultyService.GetDepartmentsAsync(), "Id", "Name");
        return View(new CreateFacultyDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateFacultyDto model)
    {
        if (!string.IsNullOrWhiteSpace(model.FacultyId) && await _facultyService.FacultyIdExistsAsync(model.FacultyId))
        {
            ModelState.AddModelError(nameof(model.FacultyId), $"Faculty ID '{model.FacultyId}' already exists.");
        }

        if (ModelState.IsValid)
        {
            var normalizedId = model.FacultyId.Trim().ToUpperInvariant();
            var email = $"{normalizedId.ToLowerInvariant()}@sims.com";

            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                ModelState.AddModelError(nameof(model.FacultyId), $"An account with email '{email}' already exists.");
            }
            else
            {
                var newUser = new AppUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = model.FirstName.Trim(),
                    LastName = model.LastName.Trim()
                };

                var result = await _userManager.CreateAsync(newUser, $"Sims@{normalizedId}1");
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(newUser, "Faculty");

                    model.FacultyId = normalizedId;
                    model.UserId = newUser.Id;
                    await _facultyService.CreateFacultyAsync(model);

                    TempData["SuccessMessage"] = $"Faculty '{model.Title} {model.FirstName} {model.LastName}' ({normalizedId}) created successfully!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
        }

        ViewBag.Departments = new SelectList(await _facultyService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var faculty = await _facultyService.GetFacultyByIdAsync(id);
        if (faculty == null) return NotFound();

        var model = new UpdateFacultyDto
        {
            Id = faculty.Id,
            Title = faculty.Title,
            FirstName = faculty.FirstName,
            LastName = faculty.LastName,
            Description = faculty.Description,
            HireDate = faculty.HireDate,
            DepartmentId = faculty.DepartmentId
        };

        ViewBag.FacultyCode = faculty.FacultyId;
        ViewBag.FacultyEmail = faculty.Email;
        ViewBag.Departments = new SelectList(await _facultyService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateFacultyDto model)
    {
        if (id != model.Id) return NotFound();

        var faculty = await _facultyService.GetFacultyByIdAsync(id);
        if (faculty == null) return NotFound();

        if (ModelState.IsValid)
        {
            await _facultyService.UpdateFacultyAsync(model);

            var appUser = !string.IsNullOrEmpty(faculty.UserId)
                ? await _userManager.FindByIdAsync(faculty.UserId)
                : await _userManager.FindByEmailAsync(faculty.Email);

            if (appUser != null)
            {
                appUser.FirstName = model.FirstName.Trim();
                appUser.LastName = model.LastName.Trim();
                await _userManager.UpdateAsync(appUser);
            }

            TempData["SuccessMessage"] = "Faculty updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.FacultyCode = faculty.FacultyId;
        ViewBag.FacultyEmail = faculty.Email;
        ViewBag.Departments = new SelectList(await _facultyService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var faculty = await _facultyService.GetFacultyByIdAsync(id);
        if (faculty != null)
        {
            var appUser = !string.IsNullOrEmpty(faculty.UserId)
                ? await _userManager.FindByIdAsync(faculty.UserId)
                : await _userManager.FindByEmailAsync(faculty.Email);

            if (appUser != null)
            {
                await _userManager.DeleteAsync(appUser);
            }

            await _facultyService.DeleteFacultyAsync(id);
            TempData["SuccessMessage"] = $"Faculty {faculty.FullName} ({faculty.FacultyId}) deleted successfully!";
        }
        return RedirectToAction(nameof(Index));
    }
}
