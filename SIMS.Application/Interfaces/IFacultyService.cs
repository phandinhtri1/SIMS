using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface IFacultyService
{
    // Faculty Portal (for logged-in Faculty)
    Task<IEnumerable<Course>> GetAssignedCoursesAsync(string userId);
    Task<Course?> GetCourseByIdAsync(Guid courseId);
    Task<IEnumerable<CourseGradeDto>> GetCourseGradesAsync(Guid courseId);
    Task UpdateGradesAsync(IEnumerable<CourseGradeUpdateDto> updates);

    // Faculty Management (CRUD for Admin)
    Task<IEnumerable<FacultyDto>> GetAllFacultiesAsync(string? searchTerm = null, Guid? departmentId = null);
    Task<FacultyDto?> GetFacultyByIdAsync(Guid id);
    Task<FacultyDetailDto?> GetFacultyDetailsAsync(Guid id);
    Task<bool> FacultyIdExistsAsync(string facultyId);
    Task<bool> CreateFacultyAsync(CreateFacultyDto dto);
    Task<bool> UpdateFacultyAsync(UpdateFacultyDto dto);
    Task<bool> DeleteFacultyAsync(Guid id);
    Task<IEnumerable<Department>> GetDepartmentsAsync();
}
