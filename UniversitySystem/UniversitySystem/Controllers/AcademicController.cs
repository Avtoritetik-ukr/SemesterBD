using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UniversitySystem.Data;
using UniversitySystem.Models;
using UniversitySystem.Services;

namespace UniversitySystem.Controllers;

public record DepartmentDto(string Name);
public record TeacherDto(string FullName, string AcademicDegree, int DepartmentId);
public record CourseDto(string Title, int Credits, int TeacherId);
public record GradeDto(int StudentId, int CourseId, int Grade);

[ApiController]
[Route("api/academic")]
public class AcademicController : ControllerBase
{
    private readonly AppDbContext _context;

    public AcademicController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments()
        => Ok(await _context.Departments.OrderBy(d => d.Id).ToListAsync());

    [HttpPost("departments")]
    public async Task<IActionResult> CreateDepartment([FromBody] DepartmentDto dto)
    {
        if (!Validator.HasRole(Request, "Deanery"))
            return StatusCode(403, new { error = "Створення кафедр доступне лише для Деканату." });

        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { error = "Назва кафедри обов'язкова." });

        try
        {
            var entity = new Department { Name = dto.Name.Trim() };
            _context.Departments.Add(entity);
            await _context.SaveChangesAsync();
            return Ok(entity);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg)
        {
            return BadRequest(new { error = $"Помилка БД ({pg.SqlState}): кафедра з такою назвою вже існує." });
        }
    }

    [HttpPut("departments/{id:int}")]
    public async Task<IActionResult> UpdateDepartment(int id, [FromBody] DepartmentDto dto)
    {
        if (!Validator.HasRole(Request, "Deanery"))
            return StatusCode(403, new { error = "Редагування кафедр доступне лише для Деканату." });

        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { error = "Назва кафедри обов'язкова." });

        var entity = await _context.Departments.FindAsync(id);
        if (entity is null)
            return NotFound(new { error = "Кафедру не знайдено." });

        entity.Name = dto.Name.Trim();

        try
        {
            await _context.SaveChangesAsync();
            return Ok(entity);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg)
        {
            return BadRequest(new { error = $"Помилка БД ({pg.SqlState}): кафедра з такою назвою вже існує." });
        }
    }

    [HttpDelete("departments/{id:int}")]
    public async Task<IActionResult> DeleteDepartment(int id)
    {
        if (!Validator.HasRole(Request, "Deanery"))
            return StatusCode(403, new { error = "Видалення кафедр доступне лише для Деканату." });

        var entity = await _context.Departments.FindAsync(id);
        if (entity is null) return NotFound();

        try
        {
            _context.Departments.Remove(entity);
            await _context.SaveChangesAsync();
            return NoContent();
        }
        catch (DbUpdateException)
        {
            return BadRequest(new { error = "Неможливо видалити кафедру, до якої прив'язані викладачі (ON DELETE RESTRICT)." });
        }
    }

    [HttpGet("teachers")]
    public async Task<IActionResult> GetTeachers()
        => Ok(await _context.Teachers.Include(t => t.Department).OrderBy(t => t.Id).ToListAsync());

    [HttpPost("teachers")]
    public async Task<IActionResult> CreateTeacher([FromBody] TeacherDto dto)
    {
        if (!Validator.HasAnyRole(Request, "Deanery", "Department"))
            return StatusCode(403, new { error = "Додавання викладачів доступне для Деканату або Кафедри." });

        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.AcademicDegree))
            return BadRequest(new { error = "Заповніть ПІБ та вчене звання викладача." });

        var entity = new Teacher
        {
            FullName = dto.FullName.Trim(),
            AcademicDegree = dto.AcademicDegree.Trim(),
            DepartmentId = dto.DepartmentId
        };
        _context.Teachers.Add(entity);
        await _context.SaveChangesAsync();
        return Ok(entity);
    }

    [HttpPut("teachers/{id:int}")]
    public async Task<IActionResult> UpdateTeacher(int id, [FromBody] TeacherDto dto)
    {
        if (!Validator.HasAnyRole(Request, "Deanery", "Department"))
            return StatusCode(403, new { error = "Редагування викладачів доступне для Деканату або Кафедри." });

        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.AcademicDegree))
            return BadRequest(new { error = "Заповніть ПІБ та вчене звання викладача." });

        var entity = await _context.Teachers.FindAsync(id);
        if (entity is null)
            return NotFound(new { error = "Викладача не знайдено." });

        if (!await _context.Departments.AnyAsync(d => d.Id == dto.DepartmentId))
            return BadRequest(new { error = "Обрану кафедру не знайдено." });

        entity.FullName = dto.FullName.Trim();
        entity.AcademicDegree = dto.AcademicDegree.Trim();
        entity.DepartmentId = dto.DepartmentId;

        await _context.SaveChangesAsync();
        return Ok(entity);
    }

    [HttpDelete("teachers/{id:int}")]
    public async Task<IActionResult> DeleteTeacher(int id)
    {
        if (!Validator.HasAnyRole(Request, "Deanery", "Department"))
            return StatusCode(403, new { error = "Видалення викладачів доступне для Деканату або Кафедри." });

        var entity = await _context.Teachers.FindAsync(id);
        if (entity is null) return NotFound();

        try
        {
            _context.Teachers.Remove(entity);
            await _context.SaveChangesAsync();
            return NoContent();
        }
        catch (DbUpdateException)
        {
            return BadRequest(new { error = "Неможливо видалити викладача, який веде дисципліни (ON DELETE RESTRICT)." });
        }
    }

    [HttpGet("courses")]
    public async Task<IActionResult> GetCourses()
        => Ok(await _context.Courses.Include(c => c.Teacher).OrderBy(c => c.Id).ToListAsync());

    [HttpPost("courses")]
    public async Task<IActionResult> CreateCourse([FromBody] CourseDto dto)
    {
        if (!Validator.HasAnyRole(Request, "Deanery", "Department"))
            return StatusCode(403, new { error = "Додавання дисциплін доступне для Деканату або Кафедри." });

        if (string.IsNullOrWhiteSpace(dto.Title) || dto.Credits <= 0)
            return BadRequest(new { error = "Вкажіть назву дисципліни та додатну кількість кредитів." });

        var entity = new Course { Title = dto.Title.Trim(), Credits = dto.Credits, TeacherId = dto.TeacherId };
        _context.Courses.Add(entity);
        await _context.SaveChangesAsync();
        return Ok(entity);
    }

    [HttpDelete("courses/{id:int}")]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        if (!Validator.HasAnyRole(Request, "Deanery", "Department"))
            return StatusCode(403, new { error = "Видалення дисциплін доступне для Деканату або Кафедри." });

        var entity = await _context.Courses.FindAsync(id);
        if (entity is null) return NotFound();

        _context.Courses.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("grades")]
    public async Task<IActionResult> GetGrades()
    {
        var list = await _context.StudentCourses
            .Include(sc => sc.Student)
            .Include(sc => sc.Course)
            .OrderBy(sc => sc.StudentId)
            .ThenBy(sc => sc.CourseId)
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("grades")]
    public async Task<IActionResult> UpsertGrade([FromBody] GradeDto dto)
    {
        if (!Validator.HasAnyRole(Request, "Deanery", "Department"))
            return StatusCode(403, new { error = "Виставлення оцінок доступне для Деканату або Кафедри." });

        try
        {
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"CALL upsert_student_grade({dto.StudentId}, {dto.CourseId}, {dto.Grade})");
            return Ok(new { message = "Оцінку збережено." });
        }
        catch (PostgresException ex)
        {
            return BadRequest(new { error = ex.MessageText });
        }
    }
}