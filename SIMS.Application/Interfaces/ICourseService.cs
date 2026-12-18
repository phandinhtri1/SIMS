using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface ICourseService
{
    Task<IEnumerable<CourseDto>> GetAllCoursesAsync(string? searchTerm = null, Guid? departmentId = null);
    Task<CourseDto?> GetCourseDtoByIdAsync(Guid id);
    Task<Course?> GetCourseByIdAsync(Guid id);
    Task<bool> CourseCodeExistsAsync(string code, Guid? excludeId = null);
    Task<bool> CreateCourseAsync(CreateCourseDto dto);
    Task<bool> UpdateCourseAsync(UpdateCourseDto dto);
    Task<bool> DeleteCourseAsync(Guid id);
    Task<IEnumerable<Department>> GetDepartmentsAsync();
    Task<IEnumerable<FacultyDto>> GetFacultiesAsync();
}
