using LessonCentre.Api.Contracts;
using LessonCentre.Api.Data;
using LessonCentre.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Controllers;

[ApiController]
[Route("api/attendance")]
public class AttendanceController : ControllerBase
{
    private readonly AppDbContext _db;

    public AttendanceController(AppDbContext db) => _db = db;

    /// <summary>
    /// شاشة الحضور: مجموعة + تاريخ، وبترجع الطلبة المسجلين وحالتهم.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<AttendanceSheetDto>> Sheet([FromQuery] int? groupId, [FromQuery] string? date)
    {
        var groups = await _db.Groups.OrderBy(g => g.GradeId).ThenBy(g => g.Name).ToListAsync();
        if (groups.Count == 0)
        {
            return NotFound(new { message = "مفيش مجموعات" });
        }

        var group = groups.FirstOrDefault(g => g.Id == groupId) ?? groups[0];
        var recent = await _db.Attendances.Where(a => a.GroupId == group.Id)
            .Select(a => a.Date).Distinct().OrderByDescending(d => d).Take(24).ToListAsync();
        var writable = HttpContext.Items["DemoCanWrite"] is true;
        var day = DateOnly.TryParse(date, out var requested) ? requested
            : !writable && recent.Count > 0 ? recent[0] : DateOnly.FromDateTime(DateTime.Today);

        var roster = await _db.Enrollments
            .Where(e => e.GroupId == group.Id && e.JoinedAt <= day && (e.LeftAt == null || e.LeftAt >= day))
            .Include(e => e.Student)
            .OrderBy(e => e.Student!.Name)
            .Select(e => new { e.StudentId, e.Student!.Name, e.Student.GuardianPhone })
            .ToListAsync();

        var saved = await _db.Attendances
            .Where(a => a.GroupId == group.Id && a.Date == day)
            .ToDictionaryAsync(a => a.StudentId, a => a);

        var rows = roster.Select(r => new AttendanceRowDto(
            r.StudentId,
            r.Name,
            r.GuardianPhone,
            saved.TryGetValue(r.StudentId, out var a) ? a.Status : (writable ? AttendanceStatus.Present : (AttendanceStatus?)null),
            saved.TryGetValue(r.StudentId, out var a2) ? a2.Note : null)).ToList();

        return Ok(new AttendanceSheetDto(group.Id, group.Name, day, rows, recent));
    }

    /// <summary>
    /// حفظ الحضور. بيشتغل تحديث أو إضافة، فممكن تعدّل نفس اليوم كذا مرة.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Save([FromBody] AttendanceSaveRequest request)
    {
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == request.GroupId);
        if (group is null)
        {
            return NotFound(new { message = "المجموعة مش موجودة" });
        }

        var existing = await _db.Attendances
            .Where(a => a.GroupId == request.GroupId && a.Date == request.Date)
            .ToDictionaryAsync(a => a.StudentId, a => a);

        var saved = 0;
        foreach (var row in request.Rows)
        {
            if (existing.TryGetValue(row.StudentId, out var record))
            {
                record.Status = row.Status;
                record.Note = row.Note;
            }
            else
            {
                _db.Attendances.Add(new Attendance
                {
                    CentreId = group.CentreId,
                    GroupId = request.GroupId,
                    StudentId = row.StudentId,
                    Date = request.Date,
                    Status = row.Status,
                    Note = row.Note
                });
            }
            saved++;
        }

        await _db.SaveChangesAsync();
        return Ok(new { saved, date = request.Date, groupId = request.GroupId });
    }

}
