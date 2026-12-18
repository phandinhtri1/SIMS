using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class CourseDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Credits { get; set; }
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public Guid? AssignedFacultyId { get; set; }
    public string AssignedFacultyName { get; set; } = string.Empty;
    public Guid? PrerequisiteCourseId { get; set; }
    public string? PrerequisiteCourseTitle { get; set; }
    public int EnrollmentCount { get; set; }
}

public class CreateCourseDto
{
    [Required(ErrorMessage = "Course Code is required.")]
    [StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Course Title is required.")]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [Required, Range(1, 10, ErrorMessage = "Credits must be between 1 and 10.")]
    public int Credits { get; set; } = 3;

    [Required(ErrorMessage = "Please select a department.")]
    public Guid DepartmentId { get; set; }

    public Guid? AssignedFacultyId { get; set; }
    public Guid? PrerequisiteCourseId { get; set; }
}

public class UpdateCourseDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Course Code is required.")]
    [StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Course Title is required.")]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [Required, Range(1, 10, ErrorMessage = "Credits must be between 1 and 10.")]
    public int Credits { get; set; }

    [Required(ErrorMessage = "Please select a department.")]
    public Guid DepartmentId { get; set; }

    public Guid? AssignedFacultyId { get; set; }
    public Guid? PrerequisiteCourseId { get; set; }
}
