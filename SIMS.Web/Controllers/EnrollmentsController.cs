using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class EnrollmentsController : Controller
{
    private readonly IEnrollmentService _enrollmentService;

    public EnrollmentsController(IEnrollmentService enrollmentService)
    {
        _enrollmentService = enrollmentService;
    }

    public async Task<IActionResult> Index(string? searchTerm, string? status, Guid? courseId, Guid? semesterId)
    {
        var enrollments = await _enrollmentService.GetAllEnrollmentsAsync(searchTerm, status, courseId, semesterId);
        var courses = (await _enrollmentService.GetCoursesForDropdownAsync())
            .Select(c => new { c.Id, Display = $"{c.Code} - {c.Title}" });
        var semesters = await _enrollmentService.GetSemestersAsync();

        ViewBag.Courses = new SelectList(courses, "Id", "Display", courseId);
        ViewBag.Semesters = new SelectList(semesters, "Id", "Name", semesterId);
        ViewBag.SearchTerm = searchTerm;
        ViewBag.SelectedStatus = status;
        ViewBag.SelectedCourseId = courseId;
        ViewBag.SelectedSemesterId = semesterId;
        return View(enrollments);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var enrollment = await _enrollmentService.GetEnrollmentByIdAsync(id);
        if (enrollment == null) return NotFound();
        return View(enrollment);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateDropdownsAsync();
        var semesters = await _enrollmentService.GetSemestersAsync();
        var activeSemester = semesters.FirstOrDefault(s => s.IsActive);

        return View(new CreateEnrollmentDto
        {
            SemesterId = activeSemester?.Id ?? Guid.Empty,
            Status = "Active"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateEnrollmentDto model)
    {
        if (ModelState.IsValid)
        {
            var (success, message) = await _enrollmentService.CreateEnrollmentAsync(model);
            if (success)
            {
                TempData["SuccessMessage"] = message;
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, message);
        }

        await PopulateDropdownsAsync(model.StudentId, model.CourseId, model.SemesterId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var enrollment = await _enrollmentService.GetEnrollmentByIdAsync(id);
        if (enrollment == null) return NotFound();

        var model = new UpdateEnrollmentDto
        {
            Id = enrollment.Id,
            StudentName = enrollment.StudentName,
            StudentCode = enrollment.StudentCode,
            CourseTitle = enrollment.CourseTitle,
            CourseCode = enrollment.CourseCode,
            SemesterName = enrollment.SemesterName,
            Status = enrollment.Status,
            Grade = enrollment.Grade
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateEnrollmentDto model)
    {
        if (id != model.Id) return NotFound();

        if (ModelState.IsValid)
        {
            await _enrollmentService.UpdateEnrollmentAsync(model);
            TempData["SuccessMessage"] = "Enrollment updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(Guid id, string status)
    {
        var validStatuses = new[] { "Active", "Pending", "Completed" };
        if (!validStatuses.Contains(status))
        {
            TempData["ErrorMessage"] = "Invalid status value.";
            return RedirectToAction(nameof(Index));
        }

        var updated = await _enrollmentService.UpdateStatusAsync(id, status);
        if (updated)
        {
            TempData["SuccessMessage"] = $"Enrollment status updated to '{status}'.";
        }
        else
        {
            TempData["ErrorMessage"] = "Enrollment record not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _enrollmentService.DeleteEnrollmentAsync(id);
        TempData["SuccessMessage"] = "Enrollment record deleted successfully!";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdownsAsync(Guid? studentId = null, Guid? courseId = null, Guid? semesterId = null)
    {
        var students = (await _enrollmentService.GetStudentsForDropdownAsync())
            .Select(s => new { s.Id, Display = $"{s.StudentId} - {s.FullName}" });
        var courses = (await _enrollmentService.GetCoursesForDropdownAsync())
            .Select(c => new { c.Id, Display = $"{c.Code} - {c.Title}" });
        var semesters = await _enrollmentService.GetSemestersAsync();

        ViewBag.Students = new SelectList(students, "Id", "Display", studentId);
        ViewBag.Courses = new SelectList(courses, "Id", "Display", courseId);
        ViewBag.Semesters = new SelectList(semesters, "Id", "Name", semesterId);
    }
}
