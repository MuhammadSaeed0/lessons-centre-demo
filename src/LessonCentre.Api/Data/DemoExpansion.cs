using System.Data;
using LessonCentre.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Data;

// Additive upgrade for the dedicated fictional demo, not a customer database migration.
public static class DemoExpansion
{
    private const string Marker = "demo.expanded-v3";
    private const string Calendar = "demo.calendar-v3";
    private static readonly string[] Names = ["ليان صبري", "مالك إدريس", "نادين عادل", "آسر رمضان", "جودي عطية", "علي جابر", "ياسمين عارف", "حمزة ناجي", "سيلين صادق", "تميم عبدون", "ريتال حلمي", "سيف نوفل", "يارا سرور", "أنس صبحي", "داليا فوزي", "إياد مرزوق", "ريم مهدي", "مروان خطاب", "لينا رضوان", "فارس خطاب", "ضحى فتح الله", "آدم جلال", "ريم خيري", "حسن يعقوب"];
    private static readonly (string name, string subject, int grade, string teacher, int fee, string days, string time, string room)[] NewGroups =
    [
        ("علوم أولى إعدادي", "علوم", 1, "أ. نجلاء صبري", 225, "الأحد والثلاثاء", "4:00 م", "قاعة 4"),
        ("عربي تانية إعدادي", "لغة عربية", 2, "أ. سامح شوقي", 240, "الاثنين والخميس", "5:00 م", "قاعة 4"),
        ("كيمياء أولى ثانوي", "كيمياء", 4, "أ. شيماء إمام", 325, "السبت والثلاثاء", "6:00 م", "قاعة 3"),
        ("عربي تالتة إعدادي", "لغة عربية", 3, "أ. سامح شوقي", 260, "الأحد والأربع", "5:30 م", "قاعة 4"),
        ("كيمياء تانية ثانوي", "كيمياء", 5, "أ. شيماء إمام", 375, "الاثنين والأربع", "6:00 م", "قاعة 3"),
        ("إنجليزي تالتة ثانوي", "لغة إنجليزية", 6, "أ. هدى شعبان", 425, "الأحد والخميس", "7:00 م", "قاعة 2")
    ];
    private static readonly (string label, DayOfWeek day)[] Week = [("الأحد", DayOfWeek.Sunday), ("الاثنين", DayOfWeek.Monday), ("الثلاثاء", DayOfWeek.Tuesday), ("الأربع", DayOfWeek.Wednesday), ("الخميس", DayOfWeek.Thursday), ("الجمعة", DayOfWeek.Friday), ("السبت", DayOfWeek.Saturday)];

    public static void Apply(AppDbContext db)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var month = new DateOnly(today.Year, today.Month, 1);
        var through = today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        // Installation and refresh must both prove the tenant and demo marker before touching rows.
        var centre = db.Centres.SingleOrDefault();
        if (centre is null || centre.Slug != "demo" || !db.Settings.IgnoreQueryFilters().Any(s => s.CentreId == centre.Id && s.Key == "demo.fictional-v2" && s.Value == "true"))
            throw new InvalidOperationException("Demo data expansion requires the dedicated fictional database.");
        var id = centre.Id;
        var calendar = db.Settings.IgnoreQueryFilters().SingleOrDefault(s => s.CentreId == id && s.Key == Calendar);
        if (calendar?.Value == through) { transaction.Commit(); return; }
        if (!db.Settings.IgnoreQueryFilters().Any(s => s.CentreId == id && s.Key == Marker))
        {
            var grades = db.Grades.ToDictionary(g => g.Order, g => g.Id);
            var subjects = db.Subjects.ToDictionary(s => s.Name, s => s.Id);
            var teachers = db.Teachers.IgnoreQueryFilters().Where(t => t.CentreId == id).ToDictionary(t => t.Name);
            foreach (var def in NewGroups)
            {
                if (teachers.ContainsKey(def.teacher)) continue;
                var teacher = new Teacher { CentreId = id, Name = def.teacher, Specialty = def.subject, Phone = "01X XXXX XXXX" };
                db.Teachers.Add(teacher);
                teachers.Add(teacher.Name, teacher);
            }
            db.SaveChanges();
            var groups = NewGroups.Select(g => new Group { CentreId = id, Name = g.name, SubjectId = subjects[g.subject], GradeId = grades[g.grade], TeacherId = teachers[g.teacher].Id, MonthlyFee = g.fee, Days = g.days, Time = g.time, Room = g.room }).ToArray();
            db.Groups.AddRange(groups);
            db.SaveChanges();
            var existing = db.Groups.IgnoreQueryFilters().Where(g => g.CentreId == id).OrderBy(g => g.Id).ToList();
            var notes = new[] { "بيحضر مجموعة المساء بعد المدرسة", "ولي الأمر يفضّل متابعة الحضور أسبوعياً", "استلم ملازم الشهر", "متابعة واجب الحصة الجاية" };
            for (var i = 0; i < Names.Length; i++)
            {
                var group = groups[i % groups.Length];
                var joined = i >= 18 ? today.AddDays(-(i - 18)) : month.AddMonths(-3).AddDays(1 + i);
                var student = new Student { CentreId = id, Name = Names[i], GradeId = group.GradeId, GuardianName = "أ. " + new[] { "أماني", "خالد", "مي", "حسام", "نهى", "وليد" }[i % 6] + " " + Names[i].Split(' ', 2)[1], GuardianPhone = "01X XXXX XXXX", JoinedAt = joined, Notes = notes[i % notes.Length] };
                db.Enrollments.Add(new Enrollment { CentreId = id, Student = student, GroupId = group.Id, JoinedAt = joined });
                var second = existing.FirstOrDefault(g => g.GradeId == group.GradeId && g.Id != group.Id);
                if (i % 3 != 0 && i < 18 && second is not null)
                    db.Enrollments.Add(new Enrollment { CentreId = id, Student = student, GroupId = second.Id, JoinedAt = joined });
            }
            db.Settings.Add(new Setting { CentreId = id, Key = Marker, Value = "true" });
            db.SaveChanges();
        }

        var groupsById = db.Groups.IgnoreQueryFilters().Where(g => g.CentreId == id).ToDictionary(g => g.Id);
        var enrollments = db.Enrollments.IgnoreQueryFilters().Where(e => e.CentreId == id).ToList();
        var earliest = month.AddMonths(-3);
        var subscriptions = db.Subscriptions.IgnoreQueryFilters().Where(s => s.CentreId == id && s.Month >= earliest && s.Month <= month)
            .Select(s => new { s.StudentId, s.Month }).ToList().Select(s => (s.StudentId, s.Month)).ToHashSet();
        foreach (var student in enrollments.GroupBy(e => e.StudentId))
        {
            for (var m = earliest; m <= month; m = m.AddMonths(1))
            {
                if (subscriptions.Contains((student.Key, m))) continue;
                var end = m.AddMonths(1);
                var groupIds = student.Where(e => e.JoinedAt < end && (e.LeftAt is null || e.LeftAt >= m))
                    .Select(e => e.GroupId).Distinct().OrderBy(g => g).ToList();
                var fees = groupIds.Select(g => groupsById[g].MonthlyFee).ToList();
                var fee = fees.Sum();
                if (fee <= 0) continue;
                var offset = (student.Key * 7 + m.Month * 3) % 10;
                var limit = m == month ? 6 : 8;
                var discount = offset == 3 ? 25m : 0m;
                var net = fee - discount;
                var ratio = offset < limit ? 1m : offset == limit ? 0.5m : 0m;
                var target = ratio > 0 ? Math.Round(net * ratio, 0, MidpointRounding.AwayFromZero) : 0m;
                // التوزيع بنسبة صافي كل صف (بعد الخصم) عشان مفيش صف يتدفع أكتر من قيمته.
                var rowNets = fees.Select((fee, index) => index == 0 ? fee - discount : fee).ToList();
                var shares = Allocation.ByFee(target, rowNets);
                var paidOn = m.AddDays(Math.Max(offset, student.Min(e => e.JoinedAt).DayNumber - m.DayNumber));
                if (paidOn > today) paidOn = today;

                for (var i = 0; i < groupIds.Count; i++)
                {
                    // الخصم بيتحط على أول مجموعة، والباقي بيتوزع بالقرش على المجموعات.
                    var row = new Subscription
                    {
                        CentreId = id,
                        StudentId = student.Key,
                        GroupId = groupIds[i],
                        Month = m,
                        Amount = fees[i],
                        Discount = i == 0 ? discount : 0m,
                        DueDate = m.AddDays(9)
                    };
                    var rowNet = row.Amount - row.Discount;
                    if (shares[i] > 0)
                        row.Payments.Add(new Payment
                        {
                            CentreId = id,
                            Amount = shares[i],
                            PaidOn = paidOn,
                            Method = (PaymentMethod)(1 + (student.Key + m.Month) % 3),
                            Note = ratio < 1m ? "دفعة أولى للاشتراك" : "اشتراك الشهر",
                            RecordedBy = "الاستقبال"
                        });
                    row.Status = rowNet <= 0 || shares[i] >= rowNet
                        ? SubscriptionStatus.Paid
                        : shares[i] > 0 ? SubscriptionStatus.Partial : SubscriptionStatus.Unpaid;
                    db.Subscriptions.Add(row);
                }
            }
        }
        var already = db.Attendances.IgnoreQueryFilters().Where(a => a.CentreId == id && a.Date >= earliest)
            .Select(a => new { a.GroupId, a.StudentId, a.Date }).ToList().Select(a => (a.GroupId, a.StudentId, a.Date)).ToHashSet();
        foreach (var e in enrollments)
        {
            var days = Week.Where(d => groupsById[e.GroupId].Days.Contains(d.label, StringComparison.Ordinal)).Select(d => d.day).ToHashSet();
            for (var date = e.JoinedAt > earliest ? e.JoinedAt : earliest; date <= today && (e.LeftAt is null || date <= e.LeftAt); date = date.AddDays(1))
            {
                if (!days.Contains(date.DayOfWeek) || !already.Add((e.GroupId, e.StudentId, date))) continue;
                var roll = (e.StudentId * 17 + e.GroupId * 11 + date.DayNumber * 7) % 100;
                var status = roll < 78 ? AttendanceStatus.Present : roll < 89 ? AttendanceStatus.Absent : roll < 96 ? AttendanceStatus.Late : AttendanceStatus.Excused;
                db.Attendances.Add(new Attendance { CentreId = id, GroupId = e.GroupId, StudentId = e.StudentId, Date = date, Status = status, Note = status == AttendanceStatus.Excused ? "ولي الأمر بلّغ الاستقبال" : status == AttendanceStatus.Late ? "وصل بعد بداية الحصة" : null });
            }
        }
        // A unique per-tenant setting marks a completed refresh. No reset, delete, or overwrite of demo records.
        if (calendar is null) db.Settings.Add(new Setting { CentreId = id, Key = Calendar, Value = through });
        else calendar.Value = through;
        db.SaveChanges();
        transaction.Commit();
    }
}
