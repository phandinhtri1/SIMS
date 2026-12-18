using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface IEnrollmentService
{
    Task<IEnumerable<EnrollmentDto>> GetAllEnrollmentsAsync(string? searchTerm = null, string? status = null, Guid? courseId = null, Guid? semesterId = null);
    Task<EnrollmentDto?> GetEnrollmentByIdAsync(Guid id);
    Task<(bool Success, string Message)> CreateEnrollmentAsync(CreateEnrollmentDto dto);
    Task<bool> UpdateEnrollmentAsync(UpdateEnrollmentDto dto);
    Task<bool> UpdateStatusAsync(Guid id, string status);
    Task<bool> DeleteEnrollmentAsync(Guid id);
    Task<IEnumerable<StudentDto>> GetStudentsForDropdownAsync();
    Task<IEnumerable<CourseDto>> GetCoursesForDropdownAsync();
    Task<IEnumerable<Semester>> GetSemestersAsync();
}
