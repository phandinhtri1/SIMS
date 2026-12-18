using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStudentService _studentService;
    private readonly ICourseService _courseService;

    public EnrollmentService(IUnitOfWork unitOfWork, IStudentService studentService, ICourseService courseService)
    {
        _unitOfWork = unitOfWork;
        _studentService = studentService;
        _courseService = courseService;
    }

    public async Task<IEnumerable<EnrollmentDto>> GetAllEnrollmentsAsync(
        string? searchTerm = null,
        string? status = null,
        Guid? courseId = null,
        Guid? semesterId = null)
    {
        var enrollments = await _unitOfWork.Repository<Enrollment>().GetAllAsync();
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToDictionary(s => s.Id);
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToDictionary(c => c.Id);
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync()).ToDictionary(s => s.Id);
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToDictionary(u => u.Id);

        var result = new List<EnrollmentDto>();

        foreach (var e in enrollments)
        {
            if (!students.TryGetValue(e.StudentId, out var student)) continue;
            if (!courses.TryGetValue(e.CourseId, out var course)) continue;

            users.TryGetValue(student.UserId, out var user);
            semesters.TryGetValue(e.SemesterId, out var semester);

            var studentName = user != null
                ? $"{user.FirstName} {user.LastName}".Trim()
                : $"Student {student.StudentId}";

            result.Add(new EnrollmentDto
            {
                Id = e.Id,
                StudentId = student.Id,
                StudentCode = student.StudentId,
                StudentName = studentName,
                StudentEmail = user?.Email ?? $"{student.StudentId.ToLower()}@sims.com",
                CourseId = course.Id,
                CourseCode = course.Code,
                CourseTitle = course.Title,
                Credits = course.Credits,
                SemesterId = e.SemesterId,
                SemesterName = semester?.Name ?? "N/A",
                EnrollmentDate = e.EnrollmentDate,
                Grade = e.Grade,
                Status = string.IsNullOrWhiteSpace(e.Status) ? "Active" : e.Status
            });
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            result = result.Where(e => e.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (courseId.HasValue && courseId.Value != Guid.Empty)
        {
            result = result.Where(e => e.CourseId == courseId.Value).ToList();
        }

        if (semesterId.HasValue && semesterId.Value != Guid.Empty)
        {
            result = result.Where(e => e.SemesterId == semesterId.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLowerInvariant();
            result = result.Where(e =>
                e.StudentName.ToLowerInvariant().Contains(term) ||
                e.StudentCode.ToLowerInvariant().Contains(term) ||
                e.CourseTitle.ToLowerInvariant().Contains(term) ||
                e.CourseCode.ToLowerInvariant().Contains(term)).ToList();
        }

        return result.OrderByDescending(e => e.EnrollmentDate).ToList();
    }

    public async Task<EnrollmentDto?> GetEnrollmentByIdAsync(Guid id)
    {
        var all = await GetAllEnrollmentsAsync();
        return all.FirstOrDefault(e => e.Id == id);
    }

    public async Task<(bool Success, string Message)> CreateEnrollmentAsync(CreateEnrollmentDto dto)
    {
        var duplicate = await _unitOfWork.Repository<Enrollment>().FindAsync(e =>
            e.StudentId == dto.StudentId &&
            e.CourseId == dto.CourseId &&
            e.SemesterId == dto.SemesterId);

        if (duplicate.Any())
        {
            return (false, "This student is already enrolled in the selected course for this semester.");
        }

        var enrollment = new Enrollment
        {
            StudentId = dto.StudentId,
            CourseId = dto.CourseId,
            SemesterId = dto.SemesterId,
            EnrollmentDate = DateTime.UtcNow,
            Status = string.IsNullOrWhiteSpace(dto.Status) ? "Active" : dto.Status.Trim(),
            Grade = dto.Grade
        };

        await _unitOfWork.Repository<Enrollment>().AddAsync(enrollment);
        var saved = await _unitOfWork.CompleteAsync() > 0;
        return saved
            ? (true, "Student enrolled in course successfully!")
            : (false, "Unable to save enrollment record.");
    }

    public async Task<bool> UpdateEnrollmentAsync(UpdateEnrollmentDto dto)
    {
        var enrollment = await _unitOfWork.Repository<Enrollment>().GetByIdAsync(dto.Id);
        if (enrollment == null) return false;

        enrollment.Status = string.IsNullOrWhiteSpace(dto.Status) ? enrollment.Status : dto.Status.Trim();
        enrollment.Grade = dto.Grade;
        enrollment.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Enrollment>().Update(enrollment);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> UpdateStatusAsync(Guid id, string status)
    {
        var enrollment = await _unitOfWork.Repository<Enrollment>().GetByIdAsync(id);
        if (enrollment == null) return false;

        enrollment.Status = status;
        enrollment.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Enrollment>().Update(enrollment);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> DeleteEnrollmentAsync(Guid id)
    {
        var enrollment = await _unitOfWork.Repository<Enrollment>().GetByIdAsync(id);
        if (enrollment == null) return false;

        _unitOfWork.Repository<Enrollment>().Remove(enrollment);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public Task<IEnumerable<StudentDto>> GetStudentsForDropdownAsync() => _studentService.GetAllStudentsAsync();

    public Task<IEnumerable<CourseDto>> GetCoursesForDropdownAsync() => _courseService.GetAllCoursesAsync();

    public async Task<IEnumerable<Semester>> GetSemestersAsync()
    {
        return (await _unitOfWork.Repository<Semester>().GetAllAsync()).OrderByDescending(s => s.StartDate).ToList();
    }
}
