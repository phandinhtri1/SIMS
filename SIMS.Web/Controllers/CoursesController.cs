using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class CoursesController : Controller
{
    private readonly ICourseService _courseService;
    private readonly IEnrollmentService _enrollmentService;

    public CoursesController(ICourseService courseService, IEnrollmentService enrollmentService)
    {
        _courseService = courseService;
        _enrollmentService = enrollmentService;
    }

    public async Task<IActionResult> Index(string? searchTerm, Guid? departmentId)
    {
        var courses = await _courseService.GetAllCoursesAsync(searchTerm, departmentId);
        ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", departmentId);
        ViewBag.SearchTerm = searchTerm;
        ViewBag.SelectedDepartmentId = departmentId;
        return View(courses);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var course = await _courseService.GetCourseDtoByIdAsync(id);
        if (course == null) return NotFound();

        var enrollments = await _enrollmentService.GetAllEnrollmentsAsync(courseId: id);
        ViewBag.CourseEnrollments = enrollments.ToList();
        return View(course);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateDropdownsAsync();
        return View(new CreateCourseDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCourseDto model)
    {
        if (!string.IsNullOrWhiteSpace(model.Code) && await _courseService.CourseCodeExistsAsync(model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), $"Course code '{model.Code}' already exists.");
        }

        if (ModelState.IsValid)
        {
            await _courseService.CreateCourseAsync(model);
            TempData["SuccessMessage"] = $"Course '{model.Code.ToUpperInvariant()} - {model.Title}' created successfully!";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdownsAsync(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var course = await _courseService.GetCourseByIdAsync(id);
        if (course == null) return NotFound();

        var model = new UpdateCourseDto
        {
            Id = course.Id,
            Code = course.Code,
            Title = course.Title,
            Description = course.Description,
            Credits = course.Credits,
            DepartmentId = course.DepartmentId,
            AssignedFacultyId = course.AssignedFacultyId,
            PrerequisiteCourseId = course.PrerequisiteCourseId
        };

        await PopulateDropdownsAsync(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId, excludeCourseId: id);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateCourseDto model)
    {
        if (id != model.Id) return NotFound();

        if (!string.IsNullOrWhiteSpace(model.Code) && await _courseService.CourseCodeExistsAsync(model.Code, id))
        {
            ModelState.AddModelError(nameof(model.Code), $"Course code '{model.Code}' already exists.");
        }

        if (ModelState.IsValid)
        {
            await _courseService.UpdateCourseAsync(model);
            TempData["SuccessMessage"] = "Course updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdownsAsync(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId, excludeCourseId: id);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _courseService.DeleteCourseAsync(id);
        TempData["SuccessMessage"] = "Course deleted successfully!";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdownsAsync(
        Guid? selectedDepartmentId = null,
        Guid? selectedFacultyId = null,
        Guid? selectedPrerequisiteId = null,
        Guid? excludeCourseId = null)
    {
        ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", selectedDepartmentId);

        var faculties = (await _courseService.GetFacultiesAsync())
            .Select(f => new { f.Id, Display = $"{f.FullName} ({f.FacultyId})" });
        ViewBag.Faculties = new SelectList(faculties, "Id", "Display", selectedFacultyId);

        var courses = (await _courseService.GetAllCoursesAsync())
            .Where(c => !excludeCourseId.HasValue || c.Id != excludeCourseId.Value)
            .Select(c => new { c.Id, Display = $"{c.Code} - {c.Title}" });
        ViewBag.Prerequisites = new SelectList(courses, "Id", "Display", selectedPrerequisiteId);
    }
}
