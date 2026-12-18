using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class StudentDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Email { get; set; } = string.Empty;
    public string Gender { get; set; } = "Unspecified";
    public DateTime DateOfBirth { get; set; }
    public string Address { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public int EnrollmentCount { get; set; }
}

public class CreateStudentDto
{
    [Required(ErrorMessage = "Student ID is required.")]
    [StringLength(20, ErrorMessage = "Student ID cannot exceed 20 characters.")]
    public string StudentId { get; set; } = string.Empty;

    [Required(ErrorMessage = "First Name is required.")]
    [StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last Name is required.")]
    [StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Gender is required.")]
    public string Gender { get; set; } = "Male";

    [EmailAddress(ErrorMessage = "Invalid email format.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Date of Birth is required.")]
    [DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; } = new DateTime(2004, 1, 1);

    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a department.")]
    public Guid DepartmentId { get; set; }

    public string UserId { get; set; } = string.Empty;
}

public class QuickCreateStudentDto
{
    [Required(ErrorMessage = "Student ID is required.")]
    [StringLength(20, ErrorMessage = "Student ID cannot exceed 20 characters.")]
    public string StudentId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full Name is required.")]
    [StringLength(100, ErrorMessage = "Full Name cannot exceed 100 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Gender is required.")]
    public string Gender { get; set; } = string.Empty;

    [Required(ErrorMessage = "Birth Date is required.")]
    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Department is required.")]
    public Guid? DepartmentId { get; set; }
}

public class UpdateStudentDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "First Name is required.")]
    [StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last Name is required.")]
    [StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Gender is required.")]
    public string Gender { get; set; } = "Male";

    [Required(ErrorMessage = "Date of Birth is required.")]
    [DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }

    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a department.")]
    public Guid DepartmentId { get; set; }
}

public class StudentDetailDto
{
    public StudentDto Student { get; set; } = new();
    public List<EnrollmentDto> Enrollments { get; set; } = new();
}
