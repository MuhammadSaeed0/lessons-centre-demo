using LessonCentre.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Data;

/// <summary>
/// ترقية قاعدة قديمة للاشتراكات لكل مجموعة: بتقسّم اشتراك كل طالب في الشهر على مجموعاته
/// بنسبة مصروفات كل مجموعة، وبتوزّع المدفوع عليها بالقرش — من غير ما تمسح أي مدفوعات.
/// </summary>
public static class SubscriptionMigration
{
    public static int Apply(AppDbContext db)
    {
        var subs = db.Subscriptions.IgnoreQueryFilters()
            .Include(s => s.Payments)
            .Where(s => s.GroupId == 0)
            .OrderBy(s => s.Id)
            .ToList();
        if (subs.Count == 0) return 0;

        var fees = db.Groups.IgnoreQueryFilters()
            .Select(g => new { g.Id, g.CentreId, g.MonthlyFee })
            .ToDictionary(g => g.Id, g => g.MonthlyFee);
        var enrollments = db.Enrollments.IgnoreQueryFilters().ToList();

        var moved = 0;
        foreach (var sub in subs)
        {
            var end = sub.Month.AddMonths(1);
            var groupIds = enrollments
                .Where(e => e.CentreId == sub.CentreId && e.StudentId == sub.StudentId
                    && e.JoinedAt < end && (e.LeftAt is null || e.LeftAt >= sub.Month))
                .Select(e => e.GroupId).Distinct().OrderBy(g => g)
                .Where(fees.ContainsKey)
                .ToList();
            if (groupIds.Count == 0) continue;

            var rowFees = groupIds.Select(g => fees[g]).ToList();
            // نفس قاعدة التوليد: الخصم على أول مجموعة، والباقي بيتوزّع بالقرش على صافي كل صف.
            var rowNets = rowFees.Select((f, i) => i == 0 ? f - sub.Discount : f).ToList();
            var paid = sub.Payments.Sum(p => p.Amount);
            var shares = Allocation.ByFee(paid, rowNets);
            var paidOn = sub.Payments.Count == 0 ? sub.Month : sub.Payments.Max(p => p.PaidOn);
            var method = sub.Payments.Count == 0 ? PaymentMethod.Cash : sub.Payments.OrderByDescending(p => p.Amount).First().Method;
            var note = sub.Payments.Count == 0 ? null : sub.Payments.OrderByDescending(p => p.Amount).First().Note;
            var recordedBy = sub.Payments.Count == 0 ? null : sub.Payments.OrderByDescending(p => p.Amount).First().RecordedBy;

            for (var i = 0; i < groupIds.Count; i++)
            {
                var row = new Subscription
                {
                    CentreId = sub.CentreId,
                    StudentId = sub.StudentId,
                    GroupId = groupIds[i],
                    Month = sub.Month,
                    Amount = rowFees[i],
                    Discount = i == 0 ? sub.Discount : 0m,
                    Status = sub.Status,
                    DueDate = sub.DueDate,
                };
                if (shares[i] > 0)
                    row.Payments.Add(new Payment
                    {
                        CentreId = sub.CentreId,
                        Amount = shares[i],
                        PaidOn = paidOn,
                        Method = method,
                        Note = note,
                        RecordedBy = recordedBy,
                    });
                db.Subscriptions.Add(row);
            }

            db.Payments.RemoveRange(sub.Payments);
            db.Subscriptions.Remove(sub);
            moved++;
        }

        return moved;
    }
}
