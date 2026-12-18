namespace SIMS.Application.DTOs;

public class DepartmentStatDto
{
    public Guid DepartmentId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int CourseCount { get; set; }
    public int FacultyCount { get; set; }
    public int EnrollmentCount { get; set; }
    public double Percentage { get; set; }
}

public class CourseStatDto
{
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int EnrollmentCount { get; set; }
    public double? AverageGrade { get; set; }
}

public class EnrollmentStatusStatDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Percentage { get; set; }
}

public class DashboardViewModelDto
{
    public int TotalStudents { get; set; }
    public int TotalCourses { get; set; }
    public int TotalFaculties { get; set; }
    public int TotalEnrollments { get; set; }
    public int ActiveEnrollmentsCount { get; set; }
    public int PendingEnrollmentsCount { get; set; }
    public int CompletedEnrollmentsCount { get; set; }
    public string ActiveSemesterName { get; set; } = "No Active Semester";

    public List<DepartmentStatDto> StudentsByDepartment { get; set; } = new();
    public List<EnrollmentDto> RecentEnrollments { get; set; } = new();
    public QuickCreateStudentDto NewStudent { get; set; } = new();
}

public class ReportsViewModelDto
{
    public int TotalStudents { get; set; }
    public int TotalCourses { get; set; }
    public int TotalFaculties { get; set; }
    public int TotalEnrollments { get; set; }
    public int TotalDepartments { get; set; }
    public double AverageGrade { get; set; }
    public double PassRate { get; set; }

    public List<DepartmentStatDto> DepartmentStats { get; set; } = new();
    public List<CourseStatDto> CourseStats { get; set; } = new();
    public List<EnrollmentStatusStatDto> StatusStats { get; set; } = new();
}

public class GlobalSearchResultDto
{
    public string Query { get; set; } = string.Empty;
    public List<StudentDto> Students { get; set; } = new();
    public List<CourseDto> Courses { get; set; } = new();
    public List<FacultyDto> Faculties { get; set; } = new();
}
