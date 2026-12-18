using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class FacultyService : IFacultyService
{
    private readonly IUnitOfWork _unitOfWork;

    public FacultyService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<Course>> GetAssignedCoursesAsync(string userId)
    {
        var faculties = await _unitOfWork.Repository<Faculty>().FindAsync(f => f.UserId == userId);
        var faculty = faculties.FirstOrDefault();

        if (faculty == null) return new List<Course>();

        var courses = await _unitOfWork.Repository<Course>().FindAsync(c => c.AssignedFacultyId == faculty.Id);
        return courses;
    }

    public async Task<Course?> GetCourseByIdAsync(Guid courseId)
    {
        return await _unitOfWork.Repository<Course>().GetByIdAsync(courseId);
    }

    public async Task<IEnumerable<CourseGradeDto>> GetCourseGradesAsync(Guid courseId)
    {
        var enrollments = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.CourseId == courseId);
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToDictionary(s => s.Id);
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToDictionary(u => u.Id);
        var result = new List<CourseGradeDto>();

        foreach (var enrollment in enrollments)
        {
            if (students.TryGetValue(enrollment.StudentId, out var student))
            {
                users.TryGetValue(student.UserId, out var user);
                var fullName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : $"Student {student.StudentId}";

                result.Add(new CourseGradeDto
                {
                    EnrollmentId = enrollment.Id,
                    StudentId = student.Id,
                    StudentCode = student.StudentId,
                    StudentName = fullName,
                    Grade = enrollment.Grade
                });
            }
        }

        return result.OrderBy(r => r.StudentCode).ToList();
    }

    public async Task UpdateGradesAsync(IEnumerable<CourseGradeUpdateDto> updates)
    {
        foreach (var update in updates)
        {
            var enrollment = await _unitOfWork.Repository<Enrollment>().GetByIdAsync(update.EnrollmentId);
            if (enrollment != null)
            {
                enrollment.Grade = update.Grade;
                if (update.Grade.HasValue && enrollment.Status == "Active")
                {
                    enrollment.Status = "Completed";
                }
                enrollment.UpdatedAt = DateTime.UtcNow;
                _unitOfWork.Repository<Enrollment>().Update(enrollment);
            }
        }
        await _unitOfWork.CompleteAsync();
    }

    public async Task<IEnumerable<FacultyDto>> GetAllFacultiesAsync(string? searchTerm = null, Guid? departmentId = null)
    {
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var depts = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToDictionary(d => d.Id);
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToDictionary(u => u.Id);
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        var courseCounts = courses
            .Where(c => c.AssignedFacultyId.HasValue)
            .GroupBy(c => c.AssignedFacultyId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var result = faculties.Select(f =>
        {
            users.TryGetValue(f.UserId, out var user);
            depts.TryGetValue(f.DepartmentId, out var dept);

            return new FacultyDto
            {
                Id = f.Id,
                UserId = f.UserId,
                FacultyId = f.FacultyId,
                Title = f.Title,
                FirstName = user?.FirstName ?? string.Empty,
                LastName = user?.LastName ?? string.Empty,
                Email = user?.Email ?? $"{f.FacultyId.ToLower()}@sims.com",
                Description = f.Description,
                HireDate = f.HireDate,
                DepartmentId = f.DepartmentId,
                DepartmentName = dept?.Name ?? "N/A",
                DepartmentCode = dept?.Code ?? "N/A",
                AssignedCoursesCount = courseCounts.GetValueOrDefault(f.Id, 0)
            };
        });

        if (departmentId.HasValue && departmentId.Value != Guid.Empty)
        {
            result = result.Where(f => f.DepartmentId == departmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLowerInvariant();
            result = result.Where(f =>
                f.FacultyId.ToLowerInvariant().Contains(term) ||
                f.FullName.ToLowerInvariant().Contains(term) ||
                f.Email.ToLowerInvariant().Contains(term) ||
                f.Description.ToLowerInvariant().Contains(term));
        }

        return result.OrderBy(f => f.FacultyId).ToList();
    }

    public async Task<FacultyDto?> GetFacultyByIdAsync(Guid id)
    {
        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(id);
        if (faculty == null) return null;

        var dept = await _unitOfWork.Repository<Department>().GetByIdAsync(faculty.DepartmentId);
        var users = await _unitOfWork.Repository<AppUser>().FindAsync(u => u.Id == faculty.UserId);
        var user = users.FirstOrDefault();

        return new FacultyDto
        {
            Id = faculty.Id,
            UserId = faculty.UserId,
            FacultyId = faculty.FacultyId,
            Title = faculty.Title,
            FirstName = user?.FirstName ?? string.Empty,
            LastName = user?.LastName ?? string.Empty,
            Email = user?.Email ?? $"{faculty.FacultyId.ToLower()}@sims.com",
            Description = faculty.Description,
            HireDate = faculty.HireDate,
            DepartmentId = faculty.DepartmentId,
            DepartmentName = dept?.Name ?? "N/A",
            DepartmentCode = dept?.Code ?? "N/A"
        };
    }

    public async Task<FacultyDetailDto?> GetFacultyDetailsAsync(Guid id)
    {
        var facultyDto = await GetFacultyByIdAsync(id);
        if (facultyDto == null) return null;

        var courses = await _unitOfWork.Repository<Course>().FindAsync(c => c.AssignedFacultyId == id);
        var depts = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToDictionary(d => d.Id);

        var assignedCourseDtos = courses.Select(c =>
        {
            depts.TryGetValue(c.DepartmentId, out var dept);
            return new CourseDto
            {
                Id = c.Id,
                Code = c.Code,
                Title = c.Title,
                Description = c.Description,
                Credits = c.Credits,
                DepartmentId = c.DepartmentId,
                DepartmentName = dept?.Name ?? "N/A",
                AssignedFacultyId = id,
                AssignedFacultyName = facultyDto.FullName
            };
        }).OrderBy(c => c.Code).ToList();

        facultyDto.AssignedCoursesCount = assignedCourseDtos.Count;

        return new FacultyDetailDto
        {
            Faculty = facultyDto,
            AssignedCourses = assignedCourseDtos
        };
    }

    public async Task<bool> FacultyIdExistsAsync(string facultyId)
    {
        var normalized = facultyId.Trim().ToUpperInvariant();
        var matches = await _unitOfWork.Repository<Faculty>().FindAsync(f => f.FacultyId.ToUpper() == normalized);
        return matches.Any();
    }

    public async Task<bool> CreateFacultyAsync(CreateFacultyDto dto)
    {
        var faculty = new Faculty
        {
            UserId = dto.UserId,
            FacultyId = dto.FacultyId.Trim().ToUpperInvariant(),
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            HireDate = dto.HireDate,
            DepartmentId = dto.DepartmentId
        };

        await _unitOfWork.Repository<Faculty>().AddAsync(faculty);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> UpdateFacultyAsync(UpdateFacultyDto dto)
    {
        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(dto.Id);
        if (faculty == null) return false;

        faculty.Title = dto.Title.Trim();
        faculty.Description = dto.Description?.Trim() ?? string.Empty;
        faculty.HireDate = dto.HireDate;
        faculty.DepartmentId = dto.DepartmentId;
        faculty.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Faculty>().Update(faculty);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> DeleteFacultyAsync(Guid id)
    {
        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(id);
        if (faculty == null) return false;

        // Unassign faculty from any courses before soft deleting
        var assignedCourses = await _unitOfWork.Repository<Course>().FindAsync(c => c.AssignedFacultyId == id);
        foreach (var course in assignedCourses)
        {
            course.AssignedFacultyId = null;
            _unitOfWork.Repository<Course>().Update(course);
        }

        faculty.IsDeleted = true;
        faculty.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Faculty>().Update(faculty);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync()
    {
        return (await _unitOfWork.Repository<Department>().GetAllAsync()).OrderBy(d => d.Name).ToList();
    }
}
