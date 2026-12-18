using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class StudentService : IStudentService
{
    private readonly IUnitOfWork _unitOfWork;

    public StudentService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<StudentDto>> GetAllStudentsAsync(string? searchTerm = null, Guid? departmentId = null)
    {
        var students = await _unitOfWork.Repository<Student>().GetAllAsync();
        var depts = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToDictionary(d => d.Id);
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToDictionary(u => u.Id);
        var enrollments = await _unitOfWork.Repository<Enrollment>().GetAllAsync();
        var enrollmentCounts = enrollments.GroupBy(e => e.StudentId).ToDictionary(g => g.Key, g => g.Count());

        var result = students.Select(s =>
        {
            users.TryGetValue(s.UserId, out var user);
            depts.TryGetValue(s.DepartmentId, out var dept);
            var fallbackEmail = $"{s.StudentId.ToLower()}@sims.com";

            return new StudentDto
            {
                Id = s.Id,
                UserId = s.UserId,
                StudentId = s.StudentId,
                FirstName = user?.FirstName ?? string.Empty,
                LastName = user?.LastName ?? string.Empty,
                Email = user?.Email ?? fallbackEmail,
                Gender = string.IsNullOrWhiteSpace(s.Gender) ? "Unspecified" : s.Gender,
                DateOfBirth = s.DateOfBirth,
                Address = s.Address,
                EnrollmentDate = s.EnrollmentDate,
                DepartmentId = s.DepartmentId,
                DepartmentName = dept?.Name ?? "N/A",
                DepartmentCode = dept?.Code ?? "N/A",
                EnrollmentCount = enrollmentCounts.GetValueOrDefault(s.Id, 0)
            };
        });

        if (departmentId.HasValue && departmentId.Value != Guid.Empty)
        {
            result = result.Where(s => s.DepartmentId == departmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLowerInvariant();
            result = result.Where(s =>
                s.StudentId.ToLowerInvariant().Contains(term) ||
                s.FullName.ToLowerInvariant().Contains(term) ||
                s.Email.ToLowerInvariant().Contains(term));
        }

        return result.OrderBy(s => s.StudentId).ToList();
    }

    public async Task<StudentDto?> GetStudentByIdAsync(Guid id)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(id);
        if (student == null) return null;

        var dept = await _unitOfWork.Repository<Department>().GetByIdAsync(student.DepartmentId);
        var users = await _unitOfWork.Repository<AppUser>().FindAsync(u => u.Id == student.UserId);
        var user = users.FirstOrDefault();

        return new StudentDto
        {
            Id = student.Id,
            UserId = student.UserId,
            StudentId = student.StudentId,
            FirstName = user?.FirstName ?? string.Empty,
            LastName = user?.LastName ?? string.Empty,
            Email = user?.Email ?? $"{student.StudentId.ToLower()}@sims.com",
            Gender = string.IsNullOrWhiteSpace(student.Gender) ? "Unspecified" : student.Gender,
            DateOfBirth = student.DateOfBirth,
            Address = student.Address,
            EnrollmentDate = student.EnrollmentDate,
            DepartmentId = student.DepartmentId,
            DepartmentName = dept?.Name ?? "N/A",
            DepartmentCode = dept?.Code ?? "N/A"
        };
    }

    public async Task<StudentDetailDto?> GetStudentDetailsAsync(Guid id)
    {
        var studentDto = await GetStudentByIdAsync(id);
        if (studentDto == null) return null;

        var enrollments = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.StudentId == id);
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToDictionary(c => c.Id);
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync()).ToDictionary(s => s.Id);

        var enrollmentDtos = enrollments
            .OrderByDescending(e => e.EnrollmentDate)
            .Select(e =>
            {
                courses.TryGetValue(e.CourseId, out var course);
                semesters.TryGetValue(e.SemesterId, out var semester);
                return new EnrollmentDto
                {
                    Id = e.Id,
                    StudentId = studentDto.Id,
                    StudentCode = studentDto.StudentId,
                    StudentName = studentDto.FullName,
                    CourseId = e.CourseId,
                    CourseCode = course?.Code ?? "N/A",
                    CourseTitle = course?.Title ?? "Unknown Course",
                    Credits = course?.Credits ?? 0,
                    SemesterId = e.SemesterId,
                    SemesterName = semester?.Name ?? "N/A",
                    EnrollmentDate = e.EnrollmentDate,
                    Grade = e.Grade,
                    Status = e.Status
                };
            }).ToList();

        studentDto.EnrollmentCount = enrollmentDtos.Count;

        return new StudentDetailDto
        {
            Student = studentDto,
            Enrollments = enrollmentDtos
        };
    }

    public async Task<bool> StudentIdExistsAsync(string studentId)
    {
        var normalized = studentId.Trim().ToUpperInvariant();
        var matches = await _unitOfWork.Repository<Student>().FindAsync(s => s.StudentId.ToUpper() == normalized);
        return matches.Any();
    }

    public async Task<bool> CreateStudentAsync(CreateStudentDto dto)
    {
        var student = new Student
        {
            UserId = dto.UserId,
            StudentId = dto.StudentId.Trim().ToUpperInvariant(),
            Gender = string.IsNullOrWhiteSpace(dto.Gender) ? "Unspecified" : dto.Gender.Trim(),
            DateOfBirth = dto.DateOfBirth,
            Address = dto.Address?.Trim() ?? string.Empty,
            DepartmentId = dto.DepartmentId,
            EnrollmentDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Student>().AddAsync(student);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> UpdateStudentAsync(UpdateStudentDto dto)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(dto.Id);
        if (student == null) return false;

        student.Gender = string.IsNullOrWhiteSpace(dto.Gender) ? student.Gender : dto.Gender.Trim();
        student.DateOfBirth = dto.DateOfBirth;
        student.Address = dto.Address?.Trim() ?? string.Empty;
        student.DepartmentId = dto.DepartmentId;
        student.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Student>().Update(student);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> DeleteStudentAsync(Guid id)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(id);
        if (student == null) return false;

        // Soft delete preserves FK integrity with Enrollments while filtering via QueryFilter
        student.IsDeleted = true;
        student.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Repository<Student>().Update(student);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync()
    {
        return (await _unitOfWork.Repository<Department>().GetAllAsync()).OrderBy(d => d.Name).ToList();
    }

    public async Task<byte[]> ExportStudentsCsvAsync(string? searchTerm = null, Guid? departmentId = null)
    {
        var students = await GetAllStudentsAsync(searchTerm, departmentId);

        var columns = new (string Header, Func<StudentDto, object?> ValueSelector)[]
        {
            ("Student ID", s => s.StudentId),
            ("First Name", s => s.FirstName),
            ("Last Name", s => s.LastName),
            ("Full Name", s => s.FullName),
            ("Email", s => s.Email),
            ("Gender", s => s.Gender),
            ("Date of Birth", s => s.DateOfBirth),
            ("Address", s => s.Address),
            ("Department Code", s => s.DepartmentCode),
            ("Department Name", s => s.DepartmentName),
            ("Enrollment Date", s => s.EnrollmentDate),
            ("Enrollments", s => s.EnrollmentCount)
        };

        return CsvExportHelper.BuildCsv(students, columns);
    }
}
