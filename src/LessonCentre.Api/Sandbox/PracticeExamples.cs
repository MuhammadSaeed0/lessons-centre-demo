using LessonCentre.Api.Data;
using LessonCentre.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Sandbox;

// Populate each fresh space from the same fictional catalogue. All displayed rows are copies.
internal static class PracticeExamples
{
    public static async Task Populate(Space space, AppDbContext db, bool guardian, CancellationToken ct)
    {
        var month = space.Month;
        var previous = month.AddMonths(-1);
        var centre = await db.Centres.AsNoTracking().FirstOrDefaultAsync(ct);
        space.Prefs.CentreName = centre?.Name ?? "";
        space.GradeLadder.AddRange(await db.Grades.AsNoTracking().OrderBy(g => g.Order).Select(g => g.Name).ToListAsync(ct));
        space.Subjects.AddRange(await db.Subjects.AsNoTracking().OrderBy(s => s.Id).Select(s => s.Name).ToListAsync(ct));

        var people = await db.Students.AsNoTracking().OrderBy(s => s.Id)
            .Select(s => new { s.Id, s.Name, Grade = s.Grade!.Name, s.GuardianName, s.GuardianPhone, s.Phone, s.IsActive, s.JoinedAt })
            .ToListAsync(ct);
        if (people.Count == 0) return;

        var chosen = guardian ? people.Take(1).ToList() : people;
        var ids = chosen.Select(p => p.Id).ToHashSet();
        foreach (var p in chosen)
        {
            space.Students.Add(new PStudent
            {
                Id = p.Id, Name = p.Name, Grade = p.Grade, GuardianName = p.GuardianName,
                GuardianPhone = p.GuardianPhone, Phone = p.Phone, Active = p.IsActive, JoinedAt = p.JoinedAt
            });
            space.BumpId(p.Id);
        }

        var teachers = await db.Teachers.AsNoTracking().OrderBy(t => t.Id)
            .Select(t => new { t.Id, t.Name, t.Phone, t.Specialty, t.IsActive }).ToListAsync(ct);
        foreach (var t in teachers)
        {
            space.Teachers.Add(new PTeacher { Id = t.Id, Name = t.Name, Phone = t.Phone, Specialty = t.Specialty ?? "", Active = t.IsActive });
            space.BumpId(t.Id);
        }

        var groups = await db.Groups.AsNoTracking().OrderBy(g => g.Id)
            .Select(g => new
            {
                g.Id, g.Name, Subject = g.Subject!.Name, Grade = g.Grade!.Name,
                g.TeacherId, g.MonthlyFee, g.Days, g.Time, g.Room, g.IsActive
            }).ToListAsync(ct);

        var members = await db.Enrollments.AsNoTracking().Where(e => e.LeftAt == null)
            .Select(e => new { e.StudentId, e.GroupId }).ToListAsync(ct);

        var visibleGroups = guardian ? members.Where(m => ids.Contains(m.StudentId)).Select(m => m.GroupId).ToHashSet() : null;
        foreach (var g in groups.Where(g => visibleGroups is null || visibleGroups.Contains(g.Id)))
        {
            space.Groups.Add(new PGroup
            {
                Id = g.Id, Name = g.Name, Subject = g.Subject, Grade = g.Grade, TeacherId = g.TeacherId,
                Fee = g.MonthlyFee, Days = g.Days, Time = g.Time, Room = g.Room ?? "", Active = g.IsActive
            });
            space.BumpId(g.Id);
        }

        foreach (var m in members.Where(m => ids.Contains(m.StudentId) && space.Groups.Any(g => g.Id == m.GroupId)))
            space.Members.Add(new PMember { StudentId = m.StudentId, GroupId = m.GroupId });

        var charges = await db.Subscriptions.AsNoTracking()
            .Where(s => (s.Month == month || s.Month == previous) && ids.Contains(s.StudentId))
            .Select(s => new
            {
                s.Id, s.StudentId, s.GroupId, s.Month, s.Amount, s.Discount,
                Payments = s.Payments.Select(p => new { p.Id, p.Amount, p.Method, p.PaidOn, p.Note }).ToList()
            }).ToListAsync(ct);

        foreach (var c in charges)
        {
            var charge = new PCharge { Id = c.Id, StudentId = c.StudentId, GroupId = c.GroupId, Month = c.Month, Amount = c.Amount, Discount = c.Discount };
            foreach (var p in c.Payments)
                charge.Payments.Add(new PPayment { Id = p.Id, Amount = p.Amount, Method = p.Method.ToString(), PaidOn = p.PaidOn, Note = p.Note });
            space.Charges.Add(charge);
            space.BumpId(c.Id);
        }

        var attendance = await db.Attendances.AsNoTracking()
            .Where(a => a.Date >= previous)
            .OrderByDescending(a => a.Date).ThenBy(a => a.GroupId).ThenBy(a => a.StudentId)
            .Take(guardian ? 8 : 140)
            .Select(a => new { a.GroupId, a.StudentId, a.Date, a.Status })
            .ToListAsync(ct);

        foreach (var a in attendance.Where(a => ids.Contains(a.StudentId) && space.Groups.Any(g => g.Id == a.GroupId)))
            space.Attendance.Add(new PAttendance { GroupId = a.GroupId, StudentId = a.StudentId, Date = a.Date, Status = a.Status.ToString() });

        if (guardian)
        {
            Log(space, "بدأت جلسة تجربة كولي أمر — نسخة مؤقتة لطالب واحد");
            return;
        }

        space.Branches.Add(new Example(2, "فرع وسط البلد", "قاعة ٥ و٦ · حصص المساء · اسم فرع وهمي"));
        space.Branches.Add(new Example(3, "فرع الحي الجديد", "قاعة ٧ و٨ · مجموعات الإعدادي · اسم فرع وهمي"));

        foreach (var student in space.Students.Take(3))
        {
            var subject = space.Members.Where(m => m.StudentId == student.Id)
                .Select(m => space.Groups.FirstOrDefault(g => g.Id == m.GroupId)?.Subject).FirstOrDefault(s => !string.IsNullOrEmpty(s)) ?? "رياضيات";
            space.Exams.Add(new Example(space.Exams.Count + 1, student.Name, $"{subject} · اختبار قصير: ١٨ / ٢٠"));
        }

        var unpaid = space.Charges.Where(c => c.Month == month)
            .Select(c => new { c.StudentId, Totals = c.Amount - c.Discount - c.Payments.Sum(p => p.Amount) })
            .Where(x => x.Totals > 0).OrderBy(x => x.StudentId).Take(2).ToList();
        foreach (var row in unpaid)
        {
            var name = space.Students.FirstOrDefault(s => s.Id == row.StudentId)?.Name ?? "";
            space.Outbox.Add(new Example(space.Outbox.Count + 1, $"ولي أمر {name}", $"مسودة غير مرسلة: تذكير بالاشتراك {row.Totals:0.##} ج.م."));
        }

        foreach (var a in space.Attendance.Where(a => a.Status == nameof(AttendanceStatus.Absent)).Take(2))
        {
            var student = space.Students.FirstOrDefault(s => s.Id == a.StudentId)?.Name ?? "";
            var group = space.Groups.FirstOrDefault(g => g.Id == a.GroupId)?.Name ?? "";
            space.Outbox.Add(new Example(space.Outbox.Count + 1, $"ولي أمر {student}", $"مسودة غير مرسلة: غياب عن حصة {group} يوم {a.Date:dd/MM}."));
        }

        Log(space, "بدأت جلسة تجربة كمدير — البيانات نسخة مؤقتة من نفس نموذج السنتر");
    }

    private static void Log(Space space, string text) =>
        space.Activity.Add(new PActivity { At = DateTime.Now.ToString("HH:mm"), Text = text });
}
