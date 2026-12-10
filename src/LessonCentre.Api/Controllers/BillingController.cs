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

        var groupNames = await _db.Groups
            .ToDictionaryAsync(g => g.Id, g => g.Name);

        var rows = subscriptions
            .OrderBy(s => s.Status)
            .ThenBy(s => s.Student?.Name)
            .ThenBy(s => groupNames.GetValueOrDefault(s.GroupId, ""))
            .Select(s => new SubscriptionRowDto(
                s.Id,
                s.StudentId,
                s.Student?.Name ?? "",
                s.Student?.Grade?.Name ?? "",
                s.GroupId,
                groupNames.GetValueOrDefault(s.GroupId, ""),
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
    /// توليد اشتراكات الشهر: اشتراك لكل طالب في كل مجموعة، لو لسه متولد.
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
            .Select(s => new { s.StudentId, s.GroupId })
            .ToListAsync();

        var created = 0;
        foreach (var enrollment in enrollments)
        {
            var fee = enrollment.Group?.MonthlyFee ?? 0m;
            if (fee <= 0) continue;
            if (existing.Any(x => x.StudentId == enrollment.StudentId && x.GroupId == enrollment.GroupId))
            {
                continue;
            }

            _db.Subscriptions.Add(new Subscription
            {
                CentreId = enrollment.CentreId,
                StudentId = enrollment.StudentId,
                GroupId = enrollment.GroupId,
                Month = monthStart,
                Amount = fee,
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
