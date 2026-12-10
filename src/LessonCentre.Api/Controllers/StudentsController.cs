using LessonCentre.Api.Contracts;
using LessonCentre.Api.Data;
using LessonCentre.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public StudentsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudentListItemDto>>> List(
        [FromQuery] string? search,
        [FromQuery] int? groupId,
        [FromQuery] bool onlyUnpaid = false)
    {
        var students = await _db.Students
            .Include(s => s.Grade)
            .OrderBy(s => s.Name)
            .ToListAsync();

        var enrollments = await _db.Enrollments
            .Include(e => e.Group)
            .ToListAsync();

        var subscriptions = await _db.Subscriptions
            .Include(s => s.Payments)
            .ToListAsync();

        var groupsByStudent = enrollments
            .GroupBy(e => e.StudentId)
            .ToDictionary(k => k.Key, v => v.ToList());

        var feeByStudent = enrollments
            .GroupBy(e => e.StudentId)
            .ToDictionary(k => k.Key, v => v.Sum(x => x.Group?.MonthlyFee ?? 0));

        var unpaidByStudent = subscriptions
            .Where(s => s.Remaining > 0)
            .GroupBy(s => s.StudentId)
            .ToDictionary(k => k.Key, v => v.Count());

        IEnumerable<Student> query = students;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s =>
                s.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.GuardianName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.GuardianPhone.Contains(term));
        }

        if (groupId.HasValue)
        {
            query = query.Where(s =>
                groupsByStudent.TryGetValue(s.Id, out var gs) && gs.Any(g => g.GroupId == groupId.Value));
        }

        if (onlyUnpaid)
        {
            query = query.Where(s => unpaidByStudent.ContainsKey(s.Id));
        }

        var result = query.Select(s => new StudentListItemDto(
            s.Id,
            s.Name,
            s.Grade?.Name ?? "",
            groupsByStudent.TryGetValue(s.Id, out var gs) ? gs.Select(g => g.Group?.Name ?? "").ToList() : new List<string>(),
            s.GuardianName,
            s.GuardianPhone,
            s.Phone,
            s.IsActive,
            s.JoinedAt,
            feeByStudent.TryGetValue(s.Id, out var fee) ? fee : 0m,
            unpaidByStudent.TryGetValue(s.Id, out var unpaid) ? unpaid : 0)).ToList();

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StudentDetailDto>> Get(int id)
    {
        var student = await _db.Students
            .Include(s => s.Grade)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student is null)
        {
            return NotFound();
        }

        var enrollments = await _db.Enrollments
            .Include(e => e.Group).ThenInclude(g => g!.Teacher)
            .Where(e => e.StudentId == id)
            .ToListAsync();

        var subscriptions = await _db.Subscriptions
            .Include(s => s.Payments)
            .Where(s => s.StudentId == id)
            .OrderByDescending(s => s.Month)
            .ToListAsync();

        var groupNames = await _db.Groups.ToDictionaryAsync(g => g.Id, g => g.Name);

        var attendance = await _db.Attendances
            .Where(a => a.StudentId == id)
            .ToListAsync();

        var present = attendance.Count(a => a.Status == AttendanceStatus.Present);
        var absent = attendance.Count(a => a.Status == AttendanceStatus.Absent);
        var late = attendance.Count(a => a.Status == AttendanceStatus.Late);
        var excused = attendance.Count(a => a.Status == AttendanceStatus.Excused);
        var total = attendance.Count;
        var rate = total == 0 ? 0 : Math.Round((present + late) * 100.0 / total, 1);

        var dto = new StudentDetailDto(
            student.Id,
            student.Name,
            student.Grade?.Name ?? "",
            student.GuardianName,
            student.GuardianPhone,
            student.Phone,
            student.IsActive,
            student.JoinedAt,
            student.Notes,
            enrollments.Select(e => new StudentGroupDto(
                e.GroupId,
                e.Group?.Name ?? "",
                e.Group?.Teacher?.Name ?? "",
                e.Group?.Days ?? "",
                e.Group?.Time ?? "",
                e.Group?.MonthlyFee ?? 0m)).ToList(),
            subscriptions.Select(s => new StudentMonthDto(
                s.Month,
                groupNames.GetValueOrDefault(s.GroupId, ""),
                s.Net,
                s.Paid,
                s.Remaining,
                StatusText(s))).ToList(),
            new AttendanceSummaryDto(total, present, absent, late, excused, rate));

        return Ok(dto);
    }

    private static string StatusText(Subscription s) => s.Status switch
    {
        SubscriptionStatus.Paid => "مدفوع",
        SubscriptionStatus.Partial => "متأخر جزئياً",
        _ => "غير مدفوع"
    };
}
