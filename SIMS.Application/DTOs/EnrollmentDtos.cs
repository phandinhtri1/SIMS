using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class EnrollmentDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int Credits { get; set; }
    public Guid SemesterId { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
    public double? Grade { get; set; }
    public string Status { get; set; } = "Active";
}

public class CreateEnrollmentDto
{
    [Required(ErrorMessage = "Please select a student.")]
    public Guid StudentId { get; set; }

    [Required(ErrorMessage = "Please select a course.")]
    public Guid CourseId { get; set; }

    [Required(ErrorMessage = "Please select a semester.")]
    public Guid SemesterId { get; set; }

    [Required(ErrorMessage = "Status is required.")]
    public string Status { get; set; } = "Active";

    [Range(0, 10, ErrorMessage = "Grade must be between 0 and 10.")]
    public double? Grade { get; set; }
}

public class UpdateEnrollmentDto
{
    public Guid Id { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Status is required.")]
    public string Status { get; set; } = "Active";

    [Range(0, 10, ErrorMessage = "Grade must be between 0 and 10.")]
    public double? Grade { get; set; }
}
