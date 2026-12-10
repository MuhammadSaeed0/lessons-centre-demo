using LessonCentre.Api.Contracts;
using LessonCentre.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Controllers;

[ApiController]
[Route("api/groups")]
public class GroupsController : ControllerBase
{
    private readonly AppDbContext _db;

    public GroupsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GroupDto>>> List()
    {
        var groups = await _db.Groups
            .Include(g => g.Subject)
            .Include(g => g.Grade)
            .Include(g => g.Teacher)
            .OrderBy(g => g.GradeId)
            .ThenBy(g => g.Name)
            .ToListAsync();

        var counts = await _db.Enrollments
            .GroupBy(e => e.GroupId)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GroupId, x => x.Count);

        return Ok(groups.Select(g => ToDto(g, counts.TryGetValue(g.Id, out var c) ? c : 0)).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GroupRosterDto>> Get(int id)
    {
        var group = await _db.Groups
            .Include(g => g.Subject)
            .Include(g => g.Grade)
            .Include(g => g.Teacher)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group is null)
        {
            return NotFound();
        }

        var students = await _db.Enrollments
            .Where(e => e.GroupId == id)
            .Include(e => e.Student)
            .Select(e => new RosterStudentDto(
                e.StudentId,
                e.Student!.Name,
                e.Student.Phone,
                null))
            .ToListAsync();

        return Ok(new GroupRosterDto(ToDto(group, students.Count), students));
    }

    internal static GroupDto ToDto(Domain.Group g, int studentCount) => new(
        g.Id,
        g.Name,
        g.Subject?.Name ?? "",
        g.Grade?.Name ?? "",
        g.Teacher?.Name ?? "",
        g.Teacher?.Phone ?? "",
        g.Days,
        g.Time,
        g.Room,
        g.MonthlyFee,
        studentCount,
        g.IsActive);
}
