using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStudentService _studentService;
    private readonly ICourseService _courseService;
    private readonly IFacultyService _facultyService;
    private readonly IEnrollmentService _enrollmentService;

    public DashboardService(
        IUnitOfWork unitOfWork,
        IStudentService studentService,
        ICourseService courseService,
        IFacultyService facultyService,
        IEnrollmentService enrollmentService)
    {
        _unitOfWork = unitOfWork;
        _studentService = studentService;
        _courseService = courseService;
        _facultyService = facultyService;
        _enrollmentService = enrollmentService;
    }

    public async Task<DashboardViewModelDto> GetDashboardDataAsync()
    {
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToList();
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToList();
        var faculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync()).ToList();
        var departments = (await _unitOfWork.Repository<Department>().GetAllAsync()).OrderBy(d => d.Name).ToList();
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync()).ToList();
        var enrollments = (await _enrollmentService.GetAllEnrollmentsAsync()).ToList();

        var totalStudents = students.Count;
        var deptStats = departments.Select(d =>
        {
            var count = students.Count(s => s.DepartmentId == d.Id);
            var pct = totalStudents > 0 ? Math.Round(count * 100.0 / totalStudents, 1) : 0;
            return new DepartmentStatDto
            {
                DepartmentId = d.Id,
                DepartmentCode = d.Code,
                DepartmentName = d.Name,
                StudentCount = count,
                CourseCount = courses.Count(c => c.DepartmentId == d.Id),
                FacultyCount = faculties.Count(f => f.DepartmentId == d.Id),
                Percentage = pct
            };
        }).ToList();

        var activeSem = semesters.FirstOrDefault(s => s.IsActive);

        return new DashboardViewModelDto
        {
            TotalStudents = totalStudents,
            TotalCourses = courses.Count,
            TotalFaculties = faculties.Count,
            TotalEnrollments = enrollments.Count,
            ActiveEnrollmentsCount = enrollments.Count(e => e.Status == "Active"),
            PendingEnrollmentsCount = enrollments.Count(e => e.Status == "Pending"),
            CompletedEnrollmentsCount = enrollments.Count(e => e.Status == "Completed"),
            ActiveSemesterName = activeSem?.Name ?? "No Active Semester",
            StudentsByDepartment = deptStats,
            RecentEnrollments = enrollments.Take(6).ToList(),
            NewStudent = new QuickCreateStudentDto { DateOfBirth = new DateTime(2004, 1, 1) }
        };
    }

    public async Task<ReportsViewModelDto> GetReportsDataAsync()
    {
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToList();
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToList();
        var faculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync()).ToList();
        var departments = (await _unitOfWork.Repository<Department>().GetAllAsync()).OrderBy(d => d.Name).ToList();
        var enrollments = (await _enrollmentService.GetAllEnrollmentsAsync()).ToList();

        var totalStudents = students.Count;
        var totalEnrollments = enrollments.Count;
        var deptLookup = departments.ToDictionary(d => d.Id);

        var deptStats = departments.Select(d =>
        {
            var deptStudentCount = students.Count(s => s.DepartmentId == d.Id);
            var deptCourseIds = courses.Where(c => c.DepartmentId == d.Id).Select(c => c.Id).ToHashSet();
            return new DepartmentStatDto
            {
                DepartmentId = d.Id,
                DepartmentCode = d.Code,
                DepartmentName = d.Name,
                StudentCount = deptStudentCount,
                CourseCount = deptCourseIds.Count,
                FacultyCount = faculties.Count(f => f.DepartmentId == d.Id),
                EnrollmentCount = enrollments.Count(e => deptCourseIds.Contains(e.CourseId)),
                Percentage = totalStudents > 0 ? Math.Round(deptStudentCount * 100.0 / totalStudents, 1) : 0
            };
        }).ToList();

        var courseStats = courses.Select(c =>
        {
            var courseEnrollments = enrollments.Where(e => e.CourseId == c.Id).ToList();
            var graded = courseEnrollments.Where(e => e.Grade.HasValue).ToList();
            deptLookup.TryGetValue(c.DepartmentId, out var dept);

            return new CourseStatDto
            {
                CourseId = c.Id,
                CourseCode = c.Code,
                CourseTitle = c.Title,
                DepartmentName = dept?.Name ?? "N/A",
                Credits = c.Credits,
                EnrollmentCount = courseEnrollments.Count,
                AverageGrade = graded.Any() ? Math.Round(graded.Average(e => e.Grade!.Value), 2) : null
            };
        }).OrderByDescending(c => c.EnrollmentCount).ThenBy(c => c.CourseCode).ToList();

        var statuses = new[] { "Active", "Pending", "Completed" };
        var statusStats = statuses.Select(st =>
        {
            var count = enrollments.Count(e => e.Status.Equals(st, StringComparison.OrdinalIgnoreCase));
            return new EnrollmentStatusStatDto
            {
                Status = st,
                Count = count,
                Percentage = totalEnrollments > 0 ? Math.Round(count * 100.0 / totalEnrollments, 1) : 0
            };
        }).ToList();

        var gradedEnrollments = enrollments.Where(e => e.Grade.HasValue).ToList();
        var avgGrade = gradedEnrollments.Any() ? Math.Round(gradedEnrollments.Average(e => e.Grade!.Value), 2) : 0;
        var passRate = gradedEnrollments.Any()
            ? Math.Round(gradedEnrollments.Count(e => e.Grade!.Value >= 5.0) * 100.0 / gradedEnrollments.Count, 1)
            : 0;

        return new ReportsViewModelDto
        {
            TotalStudents = totalStudents,
            TotalCourses = courses.Count,
            TotalFaculties = faculties.Count,
            TotalEnrollments = totalEnrollments,
            TotalDepartments = departments.Count,
            AverageGrade = avgGrade,
            PassRate = passRate,
            DepartmentStats = deptStats,
            CourseStats = courseStats,
            StatusStats = statusStats
        };
    }

    public async Task<GlobalSearchResultDto> GlobalSearchAsync(string query)
    {
        var students = (await _studentService.GetAllStudentsAsync(query)).ToList();
        var courses = (await _courseService.GetAllCoursesAsync(query)).ToList();
        var faculties = (await _facultyService.GetAllFacultiesAsync(query)).ToList();

        return new GlobalSearchResultDto
        {
            Query = query,
            Students = students,
            Courses = courses,
            Faculties = faculties
        };
    }

    public async Task<IEnumerable<Semester>> GetSemestersAsync()
    {
        return (await _unitOfWork.Repository<Semester>().GetAllAsync()).OrderByDescending(s => s.StartDate).ToList();
    }

    public async Task<bool> SetActiveSemesterAsync(Guid semesterId)
    {
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync()).ToList();
        if (!semesters.Any(s => s.Id == semesterId)) return false;

        foreach (var sem in semesters)
        {
            sem.IsActive = sem.Id == semesterId;
            sem.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Repository<Semester>().Update(sem);
        }

        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> CreateSemesterAsync(string name, DateTime startDate, DateTime endDate, bool setActive)
    {
        if (string.IsNullOrWhiteSpace(name) || endDate <= startDate) return false;

        if (setActive)
        {
            var existing = await _unitOfWork.Repository<Semester>().GetAllAsync();
            foreach (var sem in existing)
            {
                sem.IsActive = false;
                _unitOfWork.Repository<Semester>().Update(sem);
            }
        }

        var semester = new Semester
        {
            Name = name.Trim(),
            StartDate = startDate,
            EndDate = endDate,
            IsActive = setActive
        };

        await _unitOfWork.Repository<Semester>().AddAsync(semester);
        return await _unitOfWork.CompleteAsync() > 0;
    }
}
