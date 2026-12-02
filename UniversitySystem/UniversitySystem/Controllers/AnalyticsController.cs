using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversitySystem.Data;
using UniversitySystem.Models;

namespace UniversitySystem.Controllers;

public class ExportPackage
{
    public List<Department> Departments { get; set; } = new();
    public List<Teacher> Teachers { get; set; } = new();
    public List<Student> Students { get; set; } = new();
    public List<Course> Courses { get; set; } = new();
    public List<StudentCourse> StudentCourses { get; set; } = new();
}

[ApiController]
[Route("api/analytics")]
public class AnalyticsController : ControllerBase
{
    private readonly AppDbContext _context;

    public AnalyticsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview()
    {
        var performance = await _context.StudentAnalytics
            .OrderByDescending(x => x.AvgGrade)
            .ToListAsync();

        var overallAvg = performance.Any(p => p.CoursesCount > 0)
            ? Math.Round(performance.Where(p => p.CoursesCount > 0).Average(p => p.AvgGrade), 2)
            : 0;

        var topStudents = performance.Where(p => p.AvgGrade > overallAvg).ToList();

        var emptyDepartments = await _context.Departments
            .Where(d => !d.Teachers.Any())
            .Select(d => d.Name)
            .ToListAsync();

        return Ok(new
        {
            totalStudents = await _context.Students.CountAsync(),
            totalTeachers = await _context.Teachers.CountAsync(),
            totalCourses = await _context.Courses.CountAsync(),
            overallAvg,
            performance,
            topStudents,
            emptyDepartments
        });
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs()
    {
        var logs = await _context.GradeAuditLogs
            .OrderByDescending(l => l.ChangedAt)
            .Take(50)
            .ToListAsync();
        return Ok(logs);
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportJson()
    {
        var package = new ExportPackage
        {
            Departments = await _context.Departments.AsNoTracking().ToListAsync(),
            Teachers = await _context.Teachers.AsNoTracking().ToListAsync(),
            Students = await _context.Students.Include(s => s.StudentCard).AsNoTracking().ToListAsync(),
            Courses = await _context.Courses.AsNoTracking().ToListAsync(),
            StudentCourses = await _context.StudentCourses.AsNoTracking().ToListAsync()
        };
        return Ok(package);
    }

    [HttpPost("import")]
    public async Task<IActionResult> ImportJson([FromBody] ExportPackage package)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            int addedStudents = 0;
            foreach (var s in package.Students)
            {
                if (!await _context.Students.AnyAsync(x => x.FullName == s.FullName && x.GroupCode == s.GroupCode))
                {
                    var newStudent = new Student
                    {
                        FullName = s.FullName,
                        GroupCode = s.GroupCode,
                        Email = s.Email
                    };
                    _context.Students.Add(newStudent);
                    await _context.SaveChangesAsync();

                    if (s.StudentCard is not null && !await _context.StudentCards.AnyAsync(c => c.CardNumber == s.StudentCard.CardNumber))
                    {
                        _context.StudentCards.Add(new StudentCard
                        {
                            StudentId = newStudent.Id,
                            CardNumber = s.StudentCard.CardNumber,
                            IssueDate = s.StudentCard.IssueDate
                        });
                        await _context.SaveChangesAsync();
                    }
                    addedStudents++;
                }
            }
            await tx.CommitAsync();
            return Ok(new { message = $"Імпорт завершено. Додано нових студентів: {addedStudents}." });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return BadRequest(new { error = $"Помилка транзакції імпорту: {ex.Message}" });
        }
    }
}