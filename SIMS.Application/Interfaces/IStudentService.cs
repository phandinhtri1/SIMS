using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface IStudentService
{
    Task<IEnumerable<StudentDto>> GetAllStudentsAsync(string? searchTerm = null, Guid? departmentId = null);
    Task<byte[]> ExportStudentsCsvAsync(string? searchTerm = null, Guid? departmentId = null);
    Task<StudentDto?> GetStudentByIdAsync(Guid id);
    Task<StudentDetailDto?> GetStudentDetailsAsync(Guid id);
    Task<bool> StudentIdExistsAsync(string studentId);
    Task<bool> CreateStudentAsync(CreateStudentDto dto);
    Task<bool> UpdateStudentAsync(UpdateStudentDto dto);
    Task<bool> DeleteStudentAsync(Guid id);
    Task<IEnumerable<Department>> GetDepartmentsAsync();
}
