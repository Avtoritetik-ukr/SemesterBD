using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UniversitySystem.Data;
using UniversitySystem.Models;
using UniversitySystem.Services;

namespace UniversitySystem.Controllers;

public record StudentUpsertDto(string FullName, string GroupCode, string? Email, string? CardNumber, DateOnly? IssueDate);

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly AppDbContext _context;

    public StudentsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var list = await _context.Students
            .Include(s => s.StudentCard)
            .OrderBy(s => s.Id)
            .ToListAsync();
        return Ok(list);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? query, [FromQuery] string? group, [FromQuery] string mode = "linq")
    {
        query = query?.Trim() ?? string.Empty;
        group = group?.Trim() ?? string.Empty;

        if (mode.Equals("raw", StringComparison.OrdinalIgnoreCase))
        {
            var likePattern = $"%{query}%";
            var rawQuery = string.IsNullOrEmpty(group)
                ? _context.Students.FromSqlInterpolated(
                    $"SELECT * FROM students WHERE full_name ILIKE {likePattern} OR COALESCE(email, '') ILIKE {likePattern} ORDER BY id")
                : _context.Students.FromSqlInterpolated(
                    $"SELECT * FROM students WHERE (full_name ILIKE {likePattern} OR COALESCE(email, '') ILIKE {likePattern}) AND group_code = {group} ORDER BY id");

            var rawList = await rawQuery.Include(s => s.StudentCard).ToListAsync();
            return Ok(new { mode = "Parameterized Raw SQL (FromSqlInterpolated)", count = rawList.Count, items = rawList });
        }

        var linq = _context.Students.Include(s => s.StudentCard).AsQueryable();
        if (!string.IsNullOrEmpty(query))
            linq = linq.Where(s => EF.Functions.ILike(s.FullName, $"%{query}%") || (s.Email != null && EF.Functions.ILike(s.Email, $"%{query}%")));
        if (!string.IsNullOrEmpty(group))
            linq = linq.Where(s => s.GroupCode == group);

        var linqList = await linq.OrderBy(s => s.Id).ToListAsync();
        return Ok(new { mode = "Entity Framework Core LINQ", count = linqList.Count, items = linqList });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] StudentUpsertDto dto)
    {
        if (!Validator.HasRole(Request, "Deanery"))
            return StatusCode(403, new { error = "Доступ дозволено лише для ролі Деканат." });

        var validationError = Validator.ValidateStudent(dto.FullName, dto.GroupCode, dto.Email, dto.CardNumber);
        if (validationError is not null)
            return BadRequest(new { error = validationError });

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var student = new Student
            {
                FullName = dto.FullName.Trim(),
                GroupCode = dto.GroupCode.Trim().ToUpperInvariant(),
                Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim()
            };
            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(dto.CardNumber))
            {
                _context.StudentCards.Add(new StudentCard
                {
                    StudentId = student.Id,
                    CardNumber = dto.CardNumber.Trim().ToUpperInvariant(),
                    IssueDate = dto.IssueDate ?? DateOnly.FromDateTime(DateTime.UtcNow)
                });
                await _context.SaveChangesAsync();
            }

            await tx.CommitAsync();
            return Ok(student);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg)
        {
            await tx.RollbackAsync();
            return BadRequest(new { error = $"Помилка БД ({pg.SqlState}): порушення унікальності або обмежень." });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] StudentUpsertDto dto)
    {
        if (!Validator.HasRole(Request, "Deanery"))
            return StatusCode(403, new { error = "Доступ дозволено лише для ролі Деканат." });

        var validationError = Validator.ValidateStudent(dto.FullName, dto.GroupCode, dto.Email, dto.CardNumber);
        if (validationError is not null)
            return BadRequest(new { error = validationError });

        var student = await _context.Students.Include(s => s.StudentCard).FirstOrDefaultAsync(s => s.Id == id);
        if (student is null)
            return NotFound(new { error = "Студента не знайдено." });

        student.FullName = dto.FullName.Trim();
        student.GroupCode = dto.GroupCode.Trim().ToUpperInvariant();
        student.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();

        if (!string.IsNullOrWhiteSpace(dto.CardNumber))
        {
            if (student.StudentCard is null)
            {
                _context.StudentCards.Add(new StudentCard
                {
                    StudentId = student.Id,
                    CardNumber = dto.CardNumber.Trim().ToUpperInvariant(),
                    IssueDate = dto.IssueDate ?? DateOnly.FromDateTime(DateTime.UtcNow)
                });
            }
            else
            {
                student.StudentCard.CardNumber = dto.CardNumber.Trim().ToUpperInvariant();
                if (dto.IssueDate.HasValue)
                    student.StudentCard.IssueDate = dto.IssueDate.Value;
            }
        }

        try
        {
            await _context.SaveChangesAsync();
            return Ok(student);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg)
        {
            return BadRequest(new { error = $"Помилка БД ({pg.SqlState}): дублювання email або номера квитка." });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!Validator.HasRole(Request, "Deanery"))
            return StatusCode(403, new { error = "Доступ дозволено лише для ролі Деканат." });

        var student = await _context.Students.FindAsync(id);
        if (student is null)
            return NotFound();

        _context.Students.Remove(student);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}