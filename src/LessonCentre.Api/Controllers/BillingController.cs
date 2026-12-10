using LessonCentre.Api.Contracts;
using LessonCentre.Api.Data;
using LessonCentre.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Controllers;

[ApiController]
[Route("api/billing")]
public class BillingController : ControllerBase
{
    private readonly AppDbContext _db;

    public BillingController(AppDbContext db) => _db = db;

    /// <summary>
    /// اشتراكات الشهر: مين دفع، مين متأخر، وكام المتبقي.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<BillingMonthDto>> Month([FromQuery] string? month)
    {
        var monthStart = MonthHelper.Parse(month);
        var monthEnd = monthStart.AddMonths(1);

        var subscriptions = await _db.Subscriptions
            .Include(s => s.Student).ThenInclude(st => st!.Grade)
            .Include(s => s.Payments)
            .Where(s => s.Month == monthStart)
            .ToListAsync();

        var studentIds = subscriptions.Select(s => s.StudentId).Distinct().ToList();
        var groupsByStudent = await _db.Enrollments
            .Where(e => studentIds.Contains(e.StudentId) && e.JoinedAt < monthEnd && (e.LeftAt == null || e.LeftAt >= monthStart))
            .Include(e => e.Group)
            .ToListAsync();

        var lookup = groupsByStudent
            .GroupBy(e => e.StudentId)
            .ToDictionary(k => k.Key, v => v.Select(x => x.Group?.Name ?? "").ToList());

        var rows = subscriptions
            .OrderBy(s => s.Status)
            .ThenBy(s => s.Student?.Name)
            .Select(s => new SubscriptionRowDto(
                s.Id,
                s.StudentId,
                s.Student?.Name ?? "",
                s.Student?.Grade?.Name ?? "",
                lookup.TryGetValue(s.StudentId, out var gs) ? gs : new List<string>(),
                s.Amount,
                s.Discount,
                s.Paid,
                s.Remaining,
                s.Status switch
                {
                    SubscriptionStatus.Paid => "مدفوع",
                    SubscriptionStatus.Partial => "متأخر جزئياً",
                    _ => "غير مدفوع"
                },
                s.Payments.Count == 0 ? null : s.Payments.Max(p => p.PaidOn)))
            .ToList();

        var expected = rows.Sum(r => r.Amount - r.Discount);
        var collected = rows.Sum(r => r.Paid);
        var outstanding = rows.Sum(r => r.Remaining);

        return Ok(new BillingMonthDto(
            monthStart,
            expected,
            collected,
            outstanding,
            rows.Count(r => r.Status == "مدفوع"),
            rows.Count(r => r.Status == "متأخر جزئياً"),
            rows.Count(r => r.Status == "غير مدفوع"),
            rows));
    }

    /// <summary>
    /// تسجيل دفعة. بيحدّث حالة الاشتراك لوحده.
    /// </summary>
    [HttpPost("payments")]
    public async Task<ActionResult<PaymentResultDto>> Pay([FromBody] PaymentRequest request)
    {
        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "المبلغ لازم يكون أكبر من صفر" });
        }

        var sub = await _db.Subscriptions
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == request.SubscriptionId);

        if (sub is null)
        {
            return NotFound(new { message = "الاشتراك مش موجود" });
        }

        if (request.Amount > sub.Remaining)
        {
            return BadRequest(new { message = $"المتبقي على الاشتراك {sub.Remaining:0} جنيه بس" });
        }

        var payment = new Payment
        {
            CentreId = sub.CentreId,
            SubscriptionId = sub.Id,
            Amount = request.Amount,
            PaidOn = DateOnly.FromDateTime(DateTime.Today),
            Method = request.Method,
            Note = request.Note,
            RecordedBy = string.IsNullOrWhiteSpace(request.RecordedBy) ? "السكرتيرة" : request.RecordedBy
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();

        // الـ navigation بتتحدث لوحدها بعد الحفظ، فبنحسب الحالة من المدفوعات الحقيقية.
        sub.Status = sub.Remaining <= 0 ? SubscriptionStatus.Paid : SubscriptionStatus.Partial;
        await _db.SaveChangesAsync();

        return Ok(new PaymentResultDto(
            payment.Id,
            sub.Id,
            sub.Status == SubscriptionStatus.Paid ? "مدفوع" : "متأخر جزئياً",
            sub.Paid,
            sub.Remaining));
    }

    /// <summary>
    /// توليد اشتراكات الشهر لكل الطلبة النشطين، لو لسه متولدة.
    /// </summary>
    [HttpPost("generate")]
    public async Task<IActionResult> Generate([FromQuery] string? month)
    {
        var monthStart = MonthHelper.Parse(month);

        var enrollments = await _db.Enrollments
            .Include(e => e.Group)
            .Include(e => e.Student)
            .Where(e => e.LeftAt == null && e.Student!.IsActive)
            .ToListAsync();

        var existing = await _db.Subscriptions
            .Where(s => s.Month == monthStart)
            .Select(s => s.StudentId)
            .ToListAsync();

        var created = 0;
        foreach (var group in enrollments.GroupBy(e => e.StudentId))
        {
            if (existing.Contains(group.Key))
            {
                continue;
            }

            _db.Subscriptions.Add(new Subscription
            {
                CentreId = group.First().CentreId,
                StudentId = group.Key,
                Month = monthStart,
                Amount = group.Sum(e => e.Group?.MonthlyFee ?? 0m),
                Discount = 0m,
                DueDate = monthStart.AddDays(9),
                Status = SubscriptionStatus.Unpaid
            });
            created++;
        }

        await _db.SaveChangesAsync();
        return Ok(new { created, month = MonthHelper.Format(monthStart) });
    }
}
