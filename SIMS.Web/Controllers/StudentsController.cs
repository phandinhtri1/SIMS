using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class StudentsController : Controller
{
    private readonly IStudentService _studentService;
    private readonly UserManager<AppUser> _userManager;

    public StudentsController(IStudentService studentService, UserManager<AppUser> userManager)
    {
        _studentService = studentService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? searchTerm, Guid? departmentId)
    {
        var students = await _studentService.GetAllStudentsAsync(searchTerm, departmentId);
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", departmentId);
        ViewBag.SearchTerm = searchTerm;
        ViewBag.SelectedDepartmentId = departmentId;
        return View(students);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(string? searchTerm, Guid? departmentId)
    {
        var csvBytes = await _studentService.ExportStudentsCsvAsync(searchTerm, departmentId);
        var fileName = $"students_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
        return File(csvBytes, "text/csv; charset=utf-8", fileName);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var details = await _studentService.GetStudentDetailsAsync(id);
        if (details == null) return NotFound();
        return View(details);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name");
        return View(new CreateStudentDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateStudentDto model)
    {
        if (!string.IsNullOrWhiteSpace(model.StudentId) && await _studentService.StudentIdExistsAsync(model.StudentId))
        {
            ModelState.AddModelError(nameof(model.StudentId), $"Student ID '{model.StudentId}' already exists.");
        }

        if (ModelState.IsValid)
        {
            var normalizedId = model.StudentId.Trim().ToUpperInvariant();
            var email = string.IsNullOrWhiteSpace(model.Email)
                ? $"{normalizedId.ToLowerInvariant()}@sims.com"
                : model.Email.Trim().ToLowerInvariant();

            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                ModelState.AddModelError(nameof(model.Email), $"An account with email '{email}' already exists.");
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
                    await _userManager.AddToRoleAsync(newUser, "Student");

                    model.StudentId = normalizedId;
                    model.Email = email;
                    model.UserId = newUser.Id;
                    await _studentService.CreateStudentAsync(model);

                    TempData["SuccessMessage"] = $"Student {model.FirstName} {model.LastName} ({normalizedId}) created successfully!";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
        }

        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var student = await _studentService.GetStudentByIdAsync(id);
        if (student == null) return NotFound();

        var model = new UpdateStudentDto
        {
            Id = student.Id,
            FirstName = student.FirstName,
            LastName = student.LastName,
            Gender = student.Gender,
            DateOfBirth = student.DateOfBirth,
            Address = student.Address,
            DepartmentId = student.DepartmentId
        };

        ViewBag.StudentCode = student.StudentId;
        ViewBag.StudentEmail = student.Email;
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateStudentDto model)
    {
        if (id != model.Id) return NotFound();

        var student = await _studentService.GetStudentByIdAsync(id);
        if (student == null) return NotFound();

        if (ModelState.IsValid)
        {
            await _studentService.UpdateStudentAsync(model);

            var appUser = !string.IsNullOrEmpty(student.UserId)
                ? await _userManager.FindByIdAsync(student.UserId)
                : await _userManager.FindByEmailAsync(student.Email);

            if (appUser != null)
            {
                appUser.FirstName = model.FirstName.Trim();
                appUser.LastName = model.LastName.Trim();
                await _userManager.UpdateAsync(appUser);
            }

            TempData["SuccessMessage"] = "Student updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.StudentCode = student.StudentId;
        ViewBag.StudentEmail = student.Email;
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var student = await _studentService.GetStudentByIdAsync(id);
        if (student != null)
        {
            var appUser = !string.IsNullOrEmpty(student.UserId)
                ? await _userManager.FindByIdAsync(student.UserId)
                : await _userManager.FindByEmailAsync(student.Email);

            if (appUser != null)
            {
                await _userManager.DeleteAsync(appUser);
            }

            await _studentService.DeleteStudentAsync(id);
            TempData["SuccessMessage"] = $"Student {student.FullName} ({student.StudentId}) deleted successfully!";
        }
        return RedirectToAction(nameof(Index));
    }
}
