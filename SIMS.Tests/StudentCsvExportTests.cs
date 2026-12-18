using System.Text;
using FluentAssertions;
using Moq;
using SIMS.Application.Common;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Tests;

public class StudentCsvExportTests
{
    [Fact]
    public void BuildCsv_ShouldIncludeUtf8Bom_EscapeSpecialCharacters_AndNeutralizeFormulas()
    {
        var rows = new[]
        {
            new { Name = "Nguyễn Văn A", Note = "Room 101, \"Building A\"", Formula = "=CMD|'/C calc'!A0" },
            new { Name = "+Evil", Note = "Line1\nLine2", Formula = "@SUM(1+1)" }
        };

        var columns = new (string Header, Func<dynamic, object?> Selector)[]
        {
            ("Name", r => r.Name),
            ("Note", r => r.Note),
            ("Formula", r => r.Formula)
        };

        var bytes = CsvExportHelper.BuildCsv<dynamic>(rows, columns);

        var preamble = Encoding.UTF8.GetPreamble();
        bytes.Take(preamble.Length).Should().Equal(preamble);

        var csv = Encoding.UTF8.GetString(bytes, preamble.Length, bytes.Length - preamble.Length);
        csv.Should().Contain("Name,Note,Formula");
        csv.Should().Contain("Nguyễn Văn A,\"Room 101, \"\"Building A\"\"\",'=CMD|'/C calc'!A0");
        csv.Should().Contain("'+Evil,\"Line1\nLine2\",'@SUM(1+1)");
    }

    [Fact]
    public async Task ExportStudentsCsvAsync_ShouldApplySearchAndDepartmentFilters()
    {
        var itDeptId = Guid.NewGuid();
        var baDeptId = Guid.NewGuid();
        var student1Id = Guid.NewGuid();
        var student2Id = Guid.NewGuid();

        var departments = new List<Department>
        {
            new() { Id = itDeptId, Code = "IT", Name = "Information Technology" },
            new() { Id = baDeptId, Code = "BA", Name = "Business Administration" }
        };

        var users = new List<AppUser>
        {
            new() { Id = "u1", FirstName = "An", LastName = "Nguyễn", Email = "se10001@sims.com" },
            new() { Id = "u2", FirstName = "Bình", LastName = "Trần", Email = "ba20002@sims.com" }
        };

        var students = new List<Student>
        {
            new()
            {
                Id = student1Id,
                UserId = "u1",
                StudentId = "SE10001",
                Gender = "Male",
                DateOfBirth = new DateTime(2004, 5, 10),
                Address = "123 Lê Lợi, Q1",
                EnrollmentDate = new DateTime(2024, 9, 1),
                DepartmentId = itDeptId
            },
            new()
            {
                Id = student2Id,
                UserId = "u2",
                StudentId = "BA20002",
                Gender = "Female",
                DateOfBirth = new DateTime(2004, 8, 20),
                Address = "456 Hai Bà Trưng",
                EnrollmentDate = new DateTime(2024, 9, 1),
                DepartmentId = baDeptId
            }
        };

        var enrollments = new List<Enrollment>
        {
            new() { Id = Guid.NewGuid(), StudentId = student1Id }
        };

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.Repository<Student>()).Returns(CreateReadRepo(students));
        unitOfWork.Setup(u => u.Repository<Department>()).Returns(CreateReadRepo(departments));
        unitOfWork.Setup(u => u.Repository<AppUser>()).Returns(CreateReadRepo(users));
        unitOfWork.Setup(u => u.Repository<Enrollment>()).Returns(CreateReadRepo(enrollments));

        var service = new StudentService(unitOfWork.Object);

        var bytes = await service.ExportStudentsCsvAsync(searchTerm: "SE10001", departmentId: itDeptId);

        var preamble = Encoding.UTF8.GetPreamble();
        var csv = Encoding.UTF8.GetString(bytes, preamble.Length, bytes.Length - preamble.Length);

        csv.Should().StartWith("Student ID,First Name,Last Name,Full Name,Email,Gender,Date of Birth,Address,Department Code,Department Name,Enrollment Date,Enrollments");
        csv.Should().Contain("SE10001,An,Nguyễn,An Nguyễn,se10001@sims.com,Male,2004-05-10,\"123 Lê Lợi, Q1\",IT,Information Technology,2024-09-01,1");
        csv.Should().NotContain("BA20002");
    }

    private static IGenericRepository<T> CreateReadRepo<T>(IEnumerable<T> data) where T : class
    {
        var repo = new Mock<IGenericRepository<T>>();
        repo.Setup(r => r.GetAllAsync()).ReturnsAsync(data);
        return repo.Object;
    }
}
