using LessonCentre.Api.Contracts;
using LessonCentre.Api.Data;
using LessonCentre.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db) => _db = db;

    /// <summary>
    /// تقرير الشهر: دخل، متأخرات، نسبة الحضور، وتفصيل كل مجموعة.
    /// </summary>
    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlyReportDto>> Monthly([FromQuery] string? month)
    {
        var monthStart = MonthHelper.Parse(month);
        var monthEnd = monthStart.AddMonths(1);

        var centre = await _db.Centres.FirstOrDefaultAsync(c => c.Id == _db.CurrentCentreId);

        var subscriptions = await _db.Subscriptions
            .Include(s => s.Payments)
            .Where(s => s.Month == monthStart)
            .ToListAsync();

        var payments = subscriptions.SelectMany(s => s.Payments);

        var groups = await _db.Groups
            .Include(g => g.Teacher)
            .Include(g => g.Subject)
            .ToListAsync();

        var enrollments = await _db.Enrollments.ToListAsync();

        var attendance = await _db.Attendances
            .Where(a => a.Date >= monthStart && a.Date < monthEnd)
            .ToListAsync();

        var expected = subscriptions.Sum(s => s.Net);
        var collected = subscriptions.Sum(s => s.Paid);
        var outstanding = subscriptions.Sum(s => s.Remaining);
        var collectionRate = expected == 0 ? 0 : Math.Round((double)(collected / expected) * 100, 1);

        var activeGroupIds = enrollments.Select(e => e.GroupId).Distinct().ToList();

        var attendanceDto = new AttendanceReportDto(
            attendance.Select(a => new { a.GroupId, a.Date }).Distinct().Count(),
            attendance.Count,
            attendance.Count(a => a.Status == AttendanceStatus.Present),
            attendance.Count(a => a.Status == AttendanceStatus.Absent),
            attendance.Count(a => a.Status == AttendanceStatus.Late),
            attendance.Count(a => a.Status == AttendanceStatus.Excused),
            Rate(attendance));

        var feeByGroup = groups.ToDictionary(g => g.Id, g => g.MonthlyFee);
        var monthEnrollments = enrollments.Where(e => e.JoinedAt < monthEnd && (e.LeftAt is null || e.LeftAt >= monthStart)).ToList();
        var groupsByStudent = monthEnrollments.GroupBy(e => e.StudentId)
            .ToDictionary(k => k.Key, v => v.Select(x => x.GroupId).Distinct().Order().ToArray());
        var groupTotals = new Dictionary<int, (decimal Paid, decimal Remaining)>();
        foreach (var sub in subscriptions)
        {
            if (!groupsByStudent.TryGetValue(sub.StudentId, out var groupIds)) continue;
            var paidShares = Allocate(sub.Paid, groupIds, feeByGroup);
            var debtShares = Allocate(sub.Remaining, groupIds, feeByGroup);
            for (var i = 0; i < groupIds.Length; i++)
            {
                var total = groupTotals.GetValueOrDefault(groupIds[i]);
                groupTotals[groupIds[i]] = (total.Paid + paidShares[i], total.Remaining + debtShares[i]);
            }
        }
        var attendanceByGroup = attendance.ToLookup(a => a.GroupId);
        var monthStudentsByGroup = monthEnrollments.ToLookup(e => e.GroupId);
        var byGroup = groups.OrderBy(g => g.GradeId).ThenBy(g => g.Name).Select(group =>
        {
            var total = groupTotals.GetValueOrDefault(group.Id);
            return new GroupReportDto(group.Id, group.Name, group.Teacher?.Name ?? "",
                monthStudentsByGroup[group.Id].Select(e => e.StudentId).Distinct().Count(),
                total.Paid + total.Remaining, total.Paid, total.Remaining, Rate(attendanceByGroup[group.Id].ToList()));
        }).ToList();

        var studentNames = await _db.Students.ToDictionaryAsync(s => s.Id, s => new { s.Name, s.GuardianPhone });
        var topAbsentees = attendance
            .Where(a => a.Status == AttendanceStatus.Absent)
            .GroupBy(a => a.StudentId)
            .Select(g => new
            {
                StudentId = g.Key,
                Absences = g.Count(),
                GroupId = g.First().GroupId
            })
            .OrderByDescending(x => x.Absences)
            .Take(5)
            .Select(x => new AbsenteeDto(
                x.StudentId,
                studentNames.TryGetValue(x.StudentId, out var s) ? s.Name : "",
                groups.FirstOrDefault(gr => gr.Id == x.GroupId)?.Name ?? "",
                x.Absences,
                studentNames.TryGetValue(x.StudentId, out var s2) ? s2.GuardianPhone : ""))
            .ToList();

        var byMethod = payments
            .GroupBy(p => p.Method)
            .Select(g => new MethodTotalDto(
                g.Key switch
                {
                    PaymentMethod.Cash => "كاش",
                    PaymentMethod.Wallet => "محفظة إلكترونية",
                    _ => "تحويل بنكي"
                },
                g.Sum(p => p.Amount)))
            .OrderByDescending(x => x.Total)
            .ToList();

        var newStudents = await _db.Students
            .CountAsync(s => s.JoinedAt >= monthStart && s.JoinedAt < monthEnd);

        var dto = new MonthlyReportDto(
            monthStart,
            centre?.Name ?? "",
            expected,
            collected,
            outstanding,
            collectionRate,
            subscriptions.Count,
            activeGroupIds.Count,
            newStudents,
            attendanceDto,
            byGroup,
            topAbsentees,
            byMethod);

        return Ok(dto);
    }

    // Spread rounding cents by largest remainder, so group rows still sum to the exact ledger.
    private static decimal[] Allocate(decimal amount, int[] ids, IReadOnlyDictionary<int, decimal> fees)
    {
        var weights = ids.Select(id => Math.Max(0m, fees.GetValueOrDefault(id))).ToArray();
        var total = weights.Sum();
        var shares = weights.Select(w => total == 0 ? amount * 100m / ids.Length : amount * 100m * w / total).ToArray();
        var cents = shares.Select(decimal.Floor).ToArray();
        var left = (int)(amount * 100m - cents.Sum());
        foreach (var i in Enumerable.Range(0, ids.Length).OrderByDescending(i => shares[i] - cents[i]).Take(left)) cents[i]++;
        return cents.Select(c => c / 100m).ToArray();
    }

    private static double Rate(IReadOnlyCollection<Attendance> rows)
    {
        if (rows.Count == 0)
        {
            return 0;
        }
        var attended = rows.Count(a => a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late);
        return Math.Round(attended * 100.0 / rows.Count, 1);
    }
}
