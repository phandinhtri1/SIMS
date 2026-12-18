using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class CourseService : ICourseService
{
    private readonly IUnitOfWork _unitOfWork;

    public CourseService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<CourseDto>> GetAllCoursesAsync(string? searchTerm = null, Guid? departmentId = null)
    {
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToList();
        var depts = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToDictionary(d => d.Id);
        var faculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync()).ToDictionary(f => f.Id);
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToDictionary(u => u.Id);
        var courseMap = courses.ToDictionary(c => c.Id);
        var enrollments = await _unitOfWork.Repository<Enrollment>().GetAllAsync();
        var enrollmentCounts = enrollments.GroupBy(e => e.CourseId).ToDictionary(g => g.Key, g => g.Count());

        var result = courses.Select(c =>
        {
            depts.TryGetValue(c.DepartmentId, out var dept);
            string facultyName = "Unassigned";
            if (c.AssignedFacultyId.HasValue && faculties.TryGetValue(c.AssignedFacultyId.Value, out var fac))
            {
                users.TryGetValue(fac.UserId, out var facUser);
                var name = facUser != null ? $"{fac.Title} {facUser.FirstName} {facUser.LastName}".Trim() : fac.FacultyId;
                facultyName = name;
            }

            string? prereqTitle = null;
            if (c.PrerequisiteCourseId.HasValue && courseMap.TryGetValue(c.PrerequisiteCourseId.Value, out var prereq))
            {
                prereqTitle = $"{prereq.Code} - {prereq.Title}";
            }

            return new CourseDto
            {
                Id = c.Id,
                Code = c.Code,
                Title = c.Title,
                Description = c.Description,
                Credits = c.Credits,
                DepartmentId = c.DepartmentId,
                DepartmentName = dept?.Name ?? "N/A",
                DepartmentCode = dept?.Code ?? "N/A",
                AssignedFacultyId = c.AssignedFacultyId,
                AssignedFacultyName = facultyName,
                PrerequisiteCourseId = c.PrerequisiteCourseId,
                PrerequisiteCourseTitle = prereqTitle,
                EnrollmentCount = enrollmentCounts.GetValueOrDefault(c.Id, 0)
            };
        });

        if (departmentId.HasValue && departmentId.Value != Guid.Empty)
        {
            result = result.Where(c => c.DepartmentId == departmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLowerInvariant();
            result = result.Where(c =>
                c.Code.ToLowerInvariant().Contains(term) ||
                c.Title.ToLowerInvariant().Contains(term) ||
                c.Description.ToLowerInvariant().Contains(term) ||
                c.AssignedFacultyName.ToLowerInvariant().Contains(term));
        }

        return result.OrderBy(c => c.Code).ToList();
    }

    public async Task<CourseDto?> GetCourseDtoByIdAsync(Guid id)
    {
        var all = await GetAllCoursesAsync();
        return all.FirstOrDefault(c => c.Id == id);
    }

    public async Task<Course?> GetCourseByIdAsync(Guid id)
    {
        return await _unitOfWork.Repository<Course>().GetByIdAsync(id);
    }

    public async Task<bool> CourseCodeExistsAsync(string code, Guid? excludeId = null)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var matches = await _unitOfWork.Repository<Course>().FindAsync(c => c.Code.ToUpper() == normalized && (!excludeId.HasValue || c.Id != excludeId.Value));
        return matches.Any();
    }

    public async Task<bool> CreateCourseAsync(CreateCourseDto dto)
    {
        var course = new Course
        {
            Code = dto.Code.Trim().ToUpperInvariant(),
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            Credits = dto.Credits,
            DepartmentId = dto.DepartmentId,
            AssignedFacultyId = dto.AssignedFacultyId,
            PrerequisiteCourseId = dto.PrerequisiteCourseId
        };

        await _unitOfWork.Repository<Course>().AddAsync(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> UpdateCourseAsync(UpdateCourseDto dto)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(dto.Id);
        if (course == null) return false;

        course.Code = dto.Code.Trim().ToUpperInvariant();
        course.Title = dto.Title.Trim();
        course.Description = dto.Description?.Trim() ?? string.Empty;
        course.Credits = dto.Credits;
        course.DepartmentId = dto.DepartmentId;
        course.AssignedFacultyId = dto.AssignedFacultyId;
        course.PrerequisiteCourseId = dto.PrerequisiteCourseId == dto.Id ? null : dto.PrerequisiteCourseId;
        course.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Course>().Update(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> DeleteCourseAsync(Guid id)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(id);
        if (course == null) return false;

        // Clear prerequisite references from other courses
        var dependentCourses = await _unitOfWork.Repository<Course>().FindAsync(c => c.PrerequisiteCourseId == id);
        foreach (var dep in dependentCourses)
        {
            dep.PrerequisiteCourseId = null;
            _unitOfWork.Repository<Course>().Update(dep);
        }

        course.IsDeleted = true;
        course.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Course>().Update(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync()
    {
        return (await _unitOfWork.Repository<Department>().GetAllAsync()).OrderBy(d => d.Name).ToList();
    }

    public async Task<IEnumerable<FacultyDto>> GetFacultiesAsync()
    {
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToDictionary(u => u.Id);
        var depts = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToDictionary(d => d.Id);

        return faculties.Select(f =>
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
                Email = user?.Email ?? string.Empty,
                DepartmentId = f.DepartmentId,
                DepartmentName = dept?.Name ?? "N/A"
            };
        }).OrderBy(f => f.FacultyId).ToList();
    }
}
