using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class FacultyDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FacultyId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{Title} {FirstName} {LastName}".Trim();
    public string DisplayName => $"{FirstName} {LastName}".Trim();
    public string Email { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime HireDate { get; set; }
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public int AssignedCoursesCount { get; set; }
}

public class CreateFacultyDto
{
    [Required(ErrorMessage = "Faculty ID is required.")]
    [StringLength(20)]
    public string FacultyId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Academic Title is required.")]
    [StringLength(30)]
    public string Title { get; set; } = "Dr";

    [Required(ErrorMessage = "First Name is required.")]
    [StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last Name is required.")]
    [StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hire Date is required.")]
    [DataType(DataType.Date)]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Please select a department.")]
    public Guid DepartmentId { get; set; }

    public string UserId { get; set; } = string.Empty;
}

public class UpdateFacultyDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Academic Title is required.")]
    [StringLength(30)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "First Name is required.")]
    [StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last Name is required.")]
    [StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hire Date is required.")]
    [DataType(DataType.Date)]
    public DateTime HireDate { get; set; }

    [Required(ErrorMessage = "Please select a department.")]
    public Guid DepartmentId { get; set; }
}

public class FacultyDetailDto
{
    public FacultyDto Faculty { get; set; } = new();
    public List<CourseDto> AssignedCourses { get; set; } = new();
}
