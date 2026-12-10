using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using LessonCentre.Api.Data;

namespace LessonCentre.Api.Sandbox;

// Short-lived synthetic workspace, separate from the shared sample and all customer databases.
public sealed class PracticeStore : IDisposable
{
    private readonly MemoryCache _spaces = new(new MemoryCacheOptions { SizeLimit = 120 });
    public void Add(string id, Space space) => _spaces.Set(id, space, new MemoryCacheEntryOptions { Size = 1, AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30) });
    public Space? Get(string id) => _spaces.TryGetValue<Space>(id, out var value) ? value : null;
    public void Remove(string id) => _spaces.Remove(id);
    public void Dispose() => _spaces.Dispose();
}

/// <summary>
/// مساحة تجربة داخل الذاكرة: نفس شكل بيانات السنتر، لكن كل صف فيها نسخة مؤقتة
/// بتعيش ٣٠ دقيقة وبعد كده بتتمسح لوحدها. مفيش أي كتابة على داتابيز العرض.
/// </summary>
public sealed class Space
{
    public object Gate { get; } = new();
    public DateOnly Today { get; init; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly Month => new(Today.Year, Today.Month, 1);
    private int _next = 1;
    public int NewId() => _next++;
    public void BumpId(int id) { if (id >= _next) _next = id + 1; }

    public List<PStudent> Students { get; } = [];
    public List<PTeacher> Teachers { get; } = [];
    public List<PGroup> Groups { get; } = [];
    public List<PMember> Members { get; } = [];
    public List<PGradePeriod> GradePeriods { get; } = [];
    public List<string> GradeLadder { get; } = [];
    // مواد السنتر زي ما هي مسجلة عنده، مش بس اللي مستخدمة في مجموعات.
    public List<string> Subjects { get; } = [];
    public List<PCharge> Charges { get; } = [];
    public List<PAttendance> Attendance { get; } = [];
    public List<Example> Branches { get; } = [new(1, "الفرع الرئيسي", "قاعة ١ إلى ٤ · استقبال وتسجيل الطلاب")];
    public List<Example> Exams { get; } = [];
    public List<Example> Outbox { get; } = [];
    public List<PActivity> Activity { get; } = [];
    public HashSet<string> Flags { get; } = ["branches", "exams", "whatsapp", "payments", "teachers", "portal"];
    public SessionPrefs Prefs { get; } = new();
}

/// <summary>اختيارات الزائر: اسم السنتر، الصفحات، اللون الأساسي، لون الأزرار، والخط. بتخص جلسة واحدة.</summary>
public sealed class SessionPrefs
{
    public string? CentreName { get; set; }
    public HashSet<string> Pages { get; } = ["students", "groups", "teachers", "catalogue", "attendance", "billing", "report"];
    public string PrimaryColor { get; set; } = "#566472";
    public string ButtonColor { get; set; } = "#3d4855";
    public string Font { get; set; } = "plex";
}

public sealed class PStudent
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string Grade { get; set; } = "";
    public string GuardianName { get; set; } = "";
    public string GuardianPhone { get; set; } = "";
    public string? Phone { get; set; }
    public bool Active { get; set; } = true;
    public bool Graduated { get; set; }
    public DateOnly JoinedAt { get; set; }
}

public sealed class PTeacher
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Specialty { get; set; } = "";
    public bool Active { get; set; } = true;
}

public sealed class PGroup
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Grade { get; set; } = "";
    public int TeacherId { get; set; }
    public decimal Fee { get; set; }
    public string Days { get; set; } = "";
    public string Time { get; set; } = "";
    public string Room { get; set; } = "";
    public bool Active { get; set; } = true;
}

public sealed class PMember
{
    public int StudentId { get; init; }
    public int GroupId { get; init; }
}

/// <summary>فترة دراسة الطالب في صف معين: من تاريخ لتاريخ. الصفوف القديمة بتفضل مسجلة.</summary>
public sealed class PGradePeriod
{
    public int Id { get; init; }
    public int StudentId { get; init; }
    public string Grade { get; init; } = "";
    public DateOnly From { get; init; }
    public DateOnly? To { get; set; }
}

public sealed class PCharge
{
    public int Id { get; init; }
    public int StudentId { get; init; }
    // كل اشتراك بقى مربوط بمجموعة: الطالب اللي في ٣ مجموعات عليه ٣ اشتراكات في الشهر.
    public int GroupId { get; init; }
    public DateOnly Month { get; init; }
    public decimal Amount { get; set; }
    public decimal Discount { get; set; }
    public List<PPayment> Payments { get; } = [];
}

public sealed class PPayment
{
    public int Id { get; init; }
    public decimal Amount { get; init; }
    public string Method { get; init; } = "Cash";
    public DateOnly PaidOn { get; init; }
    public string? Note { get; init; }
}

public sealed class PAttendance
{
    public int GroupId { get; init; }
    public int StudentId { get; init; }
    public DateOnly Date { get; init; }
    public string Status { get; set; } = "Present";
}

public sealed class PActivity
{
    public string At { get; init; } = "";
    public string Text { get; init; } = "";
}

public record Example(int Id, string Name, string Detail);
public record PreviewRole(string Role);

public record StudentEdit(int Id, string? Name, string? Grade, string? GuardianName, string? GuardianPhone, string? Phone, bool? Active);
public record TeacherEdit(int Id, string? Name, string? Phone, string? Specialty, bool? Active);
public record GroupEdit(int Id, string? Name, string? Subject, string? Grade, int TeacherId, decimal Fee, string? Days, string? Time, string? Room, bool? Active);
public record CatalogueEdit(string? Kind, string? Name);
public record CatalogueRename(string? Kind, string? From, string? Name);
public record EnrollEdit(int StudentId, int GroupId, bool Remove);
public record RenewalEdit(int StudentId, string? Grade, string? Date);
public record GraduateEdit(int StudentId, string? Date);
public record PaymentEdit(int StudentId, decimal Amount, string? Method, string? Note, string? Month, int GroupId = 0);
public record AttendanceEntry(int StudentId, string Status);
public record AttendanceEdit(int GroupId, string? Date, List<AttendanceEntry>? Rows);
public record DraftEdit(int Id, string? To, string? Text);
public record SimpleEdit(int Id, string? Name, string? Detail);
public record DeleteEdit(string? Area, int Id, int? ReassignTo = null, string? Mode = null);
public record FlagEdit(string Key, bool On);
public record GenerateEdit(string? Month);
public record PreferencesEdit(string? CentreName, List<string>? Pages, string? PrimaryColor, string? ButtonColor, string? Font);

public static class Practice
{
    private const string Scheme = "DemoPractice";
    private static readonly string[] Methods = ["Cash", "Wallet", "Bank"];
    private static readonly string[] Statuses = ["Present", "Absent", "Late", "Excused"];
    private static readonly string[] Editable = ["students", "groups", "teachers", "payments", "attendance", "whatsapp", "branches", "exams"];
    private static readonly string[] Pages = ["students", "groups", "teachers", "catalogue", "attendance", "billing", "report"];
    private static readonly string[] Fonts = ["plex", "cairo", "tajawal", "amiri", "kufi"];
    private static readonly Regex Colour = new("^#[0-9a-f]{6}$", RegexOptions.Compiled);

    public static void AddPractice(this IServiceCollection services)
    {
        services.AddSingleton<PracticeStore>();
        services.AddAuthentication(Scheme).AddCookie(Scheme, options =>
        {
            options.Cookie.Name = "LessonCentre.Practice";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = false;
            options.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
            options.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
        });
        services.AddAuthorization();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddPolicy("practice-start", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new() { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    public static void MapPractice(this WebApplication app)
    {
        var group = app.MapGroup("/api/practice");

        group.MapPost("/start", async (PreviewRole request, HttpContext http, AppDbContext db, PracticeStore store) =>
        {
            if (request.Role is not ("Manager" or "Reception" or "Guardian")) return Results.BadRequest();
            var id = Guid.NewGuid().ToString("N");
            var space = new Space();
            await PracticeExamples.Populate(space, db, request.Role == "Guardian", http.RequestAborted);
            if (http.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } old) store.Remove(old);
            store.Add(id, space);
            var identity = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id), new(ClaimTypes.Role, request.Role)], Scheme);
            await http.SignInAsync(Scheme, new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = false });
            return Results.Ok(new { role = request.Role });
        }).RequireRateLimiting("practice-start");

        group.MapPost("/leave", async (HttpContext http, PracticeStore store) =>
        {
            if (http.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } id) store.Remove(id);
            await http.SignOutAsync(Scheme);
            return Results.NoContent();
        }).RequireAuthorization();

        group.MapGet("/state", (ClaimsPrincipal user, PracticeStore store) =>
        {
            if (Resolve(user, store) is not { } found) return Results.Unauthorized();
            var (space, role) = found;
            lock (space.Gate) return Results.Ok(State(space, role));
        }).RequireAuthorization();

        group.MapGet("/billing", (string? month, ClaimsPrincipal user, PracticeStore store) =>
        {
            if (Resolve(user, store) is not { } found) return Results.Unauthorized();
            var (space, role) = found;
            lock (space.Gate) return Results.Ok(Billing(space, Month(month, space.Month), role));
        }).RequireAuthorization();

        group.MapGet("/report", (string? month, ClaimsPrincipal user, PracticeStore store) =>
        {
            if (Resolve(user, store) is not { } found) return Results.Unauthorized();
            var (space, role) = found;
            lock (space.Gate) return Results.Ok(Report(space, Month(month, space.Month), role));
        }).RequireAuthorization();

        group.MapGet("/student/{id:int}", (int id, ClaimsPrincipal user, PracticeStore store) =>
        {
            if (Resolve(user, store) is not { } found) return Results.Unauthorized();
            var (space, role) = found;
            lock (space.Gate)
            {
                var student = space.Students.FirstOrDefault(s => s.Id == id);
                if (student is null || (role == "Guardian" && space.Students.FirstOrDefault()?.Id != id)) return Results.NotFound();
                return Results.Ok(Detail(space, student));
            }
        }).RequireAuthorization();

        group.MapGet("/attendance", (int? groupId, string? date, ClaimsPrincipal user, PracticeStore store) =>
        {
            if (Resolve(user, store) is not { } found) return Results.Unauthorized();
            var (space, _) = found;
            lock (space.Gate) return Results.Ok(Sheet(space, groupId ?? 0, date));
        }).RequireAuthorization();

        group.MapPost("/student", (StudentEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "students", space =>
            {
                var name = Text(edit.Name, 65);
                if (string.IsNullOrEmpty(name)) return Bad("اكتب اسم الطالب");
                var guardianPhone = Digits(edit.GuardianPhone);
                if (guardianPhone is null) return Bad("رقم ولي الأمر لازم يكون أرقام من ٨ لـ ١٥ خانة");
                var phone = Digits(edit.Phone);
                if (edit.Phone is { Length: > 0 } && phone is null) return Bad("رقم الطالب لازم يكون أرقام");
                var guardian = Text(edit.GuardianName, 65) ?? "";
                var grade = Text(edit.Grade, 40) ?? "";
                var existing = space.Students.FirstOrDefault(s => s.Id == edit.Id);
                if (existing is null)
                {
                    var student = new PStudent
                    {
                        Id = space.NewId(), Name = name, Grade = grade, GuardianName = guardian,
                        GuardianPhone = guardianPhone, Phone = phone, Active = edit.Active ?? true, JoinedAt = space.Today
                    };
                    space.Students.Add(student);
                    Log(space, $"ضفت طالب: {name}");
                    return Results.Ok(new { id = student.Id });
                }
                existing.Name = name;
                existing.Grade = grade;
                existing.GuardianName = guardian;
                existing.GuardianPhone = guardianPhone;
                existing.Phone = phone;
                existing.Active = edit.Active ?? existing.Active;
                Log(space, $"عدلت بيانات الطالب: {name}");
                return Results.Ok(new { id = existing.Id });
            })).RequireAuthorization();

        group.MapPost("/teacher", (TeacherEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "teachers", space =>
            {
                var name = Text(edit.Name, 65);
                if (string.IsNullOrEmpty(name)) return Bad("اكتب اسم المدرس");
                var phone = Digits(edit.Phone);
                if (edit.Phone is { Length: > 0 } && phone is null) return Bad("رقم المدرس لازم يكون أرقام");
                var specialty = Text(edit.Specialty, 60) ?? "";
                var existing = space.Teachers.FirstOrDefault(t => t.Id == edit.Id);
                if (existing is null)
                {
                    var teacher = new PTeacher { Id = space.NewId(), Name = name, Phone = phone ?? "", Specialty = specialty, Active = edit.Active ?? true };
                    space.Teachers.Add(teacher);
                    Log(space, $"ضفت مدرس: {name}");
                    return Results.Ok(new { id = teacher.Id });
                }
                existing.Name = name;
                existing.Phone = phone ?? "";
                existing.Specialty = specialty;
                existing.Active = edit.Active ?? existing.Active;
                Log(space, $"عدلت بيانات المدرس: {name}");
                return Results.Ok(new { id = existing.Id });
            })).RequireAuthorization();

        group.MapPost("/group", (GroupEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "groups", space =>
            {
                var name = Text(edit.Name, 65);
                if (string.IsNullOrEmpty(name)) return Bad("اكتب اسم المجموعة");
                if (edit.Fee < 0 || edit.Fee > 100000) return Bad("الاشتراك لازم يكون رقم بين صفر و١٠٠٠٠٠");
                // المدرس اختياري: صفر معناها إن المجموعة من غير مدرس.
                var teacher = edit.TeacherId == 0 ? null : space.Teachers.FirstOrDefault(t => t.Id == edit.TeacherId);
                if (edit.TeacherId != 0 && teacher is null) return Bad("اختار مدرس من القائمة");
                var subject = Text(edit.Subject, 40) ?? "";
                var grade = Text(edit.Grade, 40) ?? "";
                // المادة والصف لازم يكونوا من قوايم السنتر نفسه، عشان التقارير والمجموعات تفضل متسقة.
                if (space.Subjects.Count > 0 && !space.Subjects.Any(s => SameName(s, subject))) return Bad("اختار المادة من مواد السنتر");
                if (space.GradeLadder.Count > 0 && !space.GradeLadder.Any(g => SameName(g, grade))) return Bad("اختار الصف من صفوف السنتر");
                var days = Text(edit.Days, 60) ?? "";
                var time = Text(edit.Time, 40) ?? "";
                var room = Text(edit.Room, 30) ?? "";
                var existing = space.Groups.FirstOrDefault(g => g.Id == edit.Id);
                if (existing is null)
                {
                    var created = new PGroup
                    {
                        Id = space.NewId(), Name = name, Subject = subject, Grade = grade, TeacherId = teacher?.Id ?? 0,
                        Fee = edit.Fee, Days = days, Time = time, Room = room, Active = edit.Active ?? true
                    };
                    space.Groups.Add(created);
                    Log(space, $"ضفت مجموعة: {name} · {teacher?.Name ?? "من غير مدرس"}");
                    return Results.Ok(new { id = created.Id });
                }                existing.Name = name;
                existing.Subject = subject;
                existing.Grade = grade;
                existing.TeacherId = teacher?.Id ?? 0;
                existing.Fee = edit.Fee;
                existing.Days = days;
                existing.Time = time;
                existing.Room = room;
                existing.Active = edit.Active ?? existing.Active;
                Log(space, $"عدلت المجموعة: {name}");
                return Results.Ok(new { id = existing.Id });
            })).RequireAuthorization();

        // الصفوف والمواد اللي السنتر بيشتغل بيها. اللي بيتضاف هنا بيظهر على طول في قوايم إضافة المجموعة.
        group.MapPost("/catalogue", (CatalogueEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "groups", space =>
            {
                var kind = edit.Kind;
                if (kind is not ("grade" or "subject")) return Results.BadRequest();
                var name = Text(edit.Name, 40);
                if (string.IsNullOrEmpty(name)) return Bad(kind == "grade" ? "اكتب اسم الصف" : "اكتب اسم المادة");
                if (name.Length < 2) return Bad("الاسم قصير أوي. خليه حرفين على الأقل.");
                var list = kind == "grade" ? space.GradeLadder : space.Subjects;
                if (list.Any(x => SameName(x, name)))
                    return Bad(kind == "grade" ? "الصف ده موجود في السنتر بالفعل" : "المادة دي موجودة في السنتر بالفعل");
                if (list.Count >= 20) return Bad("الحد الأقصى 20. امسح واحد الأول.");
                list.Add(name);
                Log(space, kind == "grade" ? $"ضفت صف: {name}" : $"ضفت مادة: {name}");
                return Results.Ok(new { kind, name });
            })).RequireAuthorization();

        // مسح صف أو مادة: بيتوقف لو عليه طلبة أو مجموعات، عشان مايفضلش سجل معلق في الهوا.
        group.MapPost("/catalogue/delete", (CatalogueEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "groups", space =>
            {
                var kind = edit.Kind;
                if (kind is not ("grade" or "subject")) return Results.BadRequest();
                var name = Text(edit.Name, 40) ?? "";
                var list = kind == "grade" ? space.GradeLadder : space.Subjects;
                var existing = list.FirstOrDefault(x => SameName(x, name));
                if (existing is null) return NotFound(kind == "grade" ? "الصف مش موجود" : "المادة مش موجودة");
                if (list.Count <= 1) return Bad(kind == "grade" ? "ماينفعش تمسح آخر صف في السنتر" : "ماينفعش تمسح آخر مادة في السنتر");
                if (kind == "grade")
                {
                    var students = space.Students.Count(s => SameName(s.Grade, existing));
                    var onGrade = space.Groups.Count(g => SameName(g.Grade, existing));
                    if (students > 0 || onGrade > 0) return Bad(UsedMessage(true, students, onGrade));
                }
                else
                {
                    var onSubject = space.Groups.Count(g => SameName(g.Subject, existing));
                    if (onSubject > 0) return Bad(UsedMessage(false, 0, onSubject));
                }
                list.Remove(existing);
                Log(space, kind == "grade" ? $"مسحت صف: {existing}" : $"مسحت مادة: {existing}");
                return Results.Ok();
            })).RequireAuthorization();

        // تعديل اسم صف أو مادة: الاسم بيتغيّر في القايمة وفي كل مكان بيستخدمه.
        // اسم المجموعة المحفوظ بيفضل زي ما هو، عشان الاسم مايتغيّرش تحت إيد صاحبه.
        group.MapPost("/catalogue/rename", (CatalogueRename edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "groups", space =>
            {
                var kind = edit.Kind;
                if (kind is not ("grade" or "subject")) return Results.BadRequest();
                var from = Text(edit.From, 40) ?? "";
                var to = Text(edit.Name, 40);
                if (string.IsNullOrEmpty(to)) return Bad(kind == "grade" ? "اكتب اسم الصف" : "اكتب اسم المادة");
                if (to.Length < 2) return Bad("الاسم قصير أوي. خليه حرفين على الأقل.");
                var list = kind == "grade" ? space.GradeLadder : space.Subjects;
                var existing = list.FirstOrDefault(x => SameName(x, from));
                if (existing is null) return NotFound(kind == "grade" ? "الصف مش موجود" : "المادة مش موجودة");
                if (list.Any(x => !SameName(x, existing) && SameName(x, to)))
                    return Bad(kind == "grade" ? "الصف ده موجود في السنتر بالفعل" : "المادة دي موجودة في السنتر بالفعل");
                if (SameName(existing, to)) return Results.Ok(new { kind, name = existing });
                list[list.IndexOf(existing)] = to;
                if (kind == "grade")
                {
                    foreach (var g in space.Groups.Where(g => SameName(g.Grade, existing))) g.Grade = to;
                    foreach (var st in space.Students.Where(st => SameName(st.Grade, existing))) st.Grade = to;
                }
                else
                {
                    foreach (var g in space.Groups.Where(g => SameName(g.Subject, existing))) g.Subject = to;
                }
                Log(space, kind == "grade" ? $"عدلت اسم الصف: {existing} ← {to}" : $"عدلت اسم المادة: {existing} ← {to}");
                return Results.Ok(new { kind, name = to });
            })).RequireAuthorization();

        group.MapPost("/enroll", (EnrollEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "groups", space =>
            {
                var student = space.Students.FirstOrDefault(s => s.Id == edit.StudentId);
                var target = space.Groups.FirstOrDefault(g => g.Id == edit.GroupId);
                if (student is null || target is null) return NotFound("الطالب أو المجموعة مش موجودين");
                var member = space.Members.FirstOrDefault(m => m.StudentId == student.Id && m.GroupId == target.Id);
                if (edit.Remove)
                {
                    if (member is null) return Bad("الطالب مش مسجل في المجموعة دي");
                    space.Members.Remove(member);
                    Log(space, $"شلت {student.Name} من {target.Name}");
                    return Results.Ok();
                }
                if (member is not null) return Bad("الطالب مسجل في المجموعة دي بالفعل");
                if (student.Graduated) return Bad("الطالب متخرج. مش هينفع تسجله في مجموعة.");
                // المجموعة بتقبل طلبة صفها بس. التسجيلات القديمة بتفضل زي ما هي.
                if (!SameGrade(student.Grade, target.Grade))
                    return Bad($"المجموعة دي لطلبة {target.Grade} بس، والطالب في {student.Grade}. سجّله في مجموعة من صفه.");
                space.Members.Add(new PMember { StudentId = student.Id, GroupId = target.Id });
                Log(space, $"سجلت {student.Name} في {target.Name}");
                return Results.Ok();
            })).RequireAuthorization();

        // تجديد العام الدراسي لطالب واحد: بيسجل الصف الجديد ويحتفظ بكل الفترات القديمة.
        group.MapPost("/renewal", (RenewalEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "students", space =>
            {
                var student = space.Students.FirstOrDefault(s => s.Id == edit.StudentId);
                if (student is null) return NotFound("الطالب مش موجود");
                if (student.Graduated) return Bad("الطالب متخرج. السجل محفوظ زي ما هو.");
                var grade = Text(edit.Grade, 40);
                if (string.IsNullOrEmpty(grade)) return Bad("اختار الصف الجديد");
                if (!space.GradeLadder.Contains(grade)) return Bad("الصف ده مش من صفوف السنتر");
                var date = space.Today;
                if (!string.IsNullOrWhiteSpace(edit.Date) && DateOnly.TryParse(edit.Date, out var parsed)) date = parsed;
                var open = space.GradePeriods.LastOrDefault(p => p.StudentId == student.Id && p.To is null);
                if (open is null)
                {
                    open = new PGradePeriod { Id = space.NewId(), StudentId = student.Id, Grade = student.Grade, From = student.JoinedAt };
                    space.GradePeriods.Add(open);
                }
                if (date <= open.From) return Bad("تاريخ التسجيل الجديد لازم يكون بعد بداية الصف الحالي");
                open.To = date.AddDays(-1);
                space.GradePeriods.Add(new PGradePeriod { Id = space.NewId(), StudentId = student.Id, Grade = grade, From = date });
                var previous = student.Grade;
                student.Grade = grade;
                Log(space, previous == grade
                    ? $"سجلت {student.Name} في نفس الصف {grade} للعام الجديد"
                    : $"نقلت {student.Name} من {previous} إلى {grade}");
                return Results.Ok(new { grade, from = date.ToString("yyyy-MM-dd") });
            })).RequireAuthorization();

        // تخرج يدوي لطالب في آخر صف: بيقفل فترة الصف الحالي وبيحفظ كل السجل.
        group.MapPost("/graduate", (GraduateEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "students", space =>
            {
                var student = space.Students.FirstOrDefault(s => s.Id == edit.StudentId);
                if (student is null) return NotFound("الطالب مش موجود");
                if (student.Graduated) return Bad("الطالب متخرج بالفعل");
                var ladder = space.GradeLadder;
                if (ladder.Count == 0 || ladder[^1] != student.Grade) return Bad("التخرج متاح لطلبة آخر صف بس");
                var date = space.Today;
                if (!string.IsNullOrWhiteSpace(edit.Date) && DateOnly.TryParse(edit.Date, out var parsed)) date = parsed;
                var open = space.GradePeriods.LastOrDefault(p => p.StudentId == student.Id && p.To is null);
                if (open is null)
                {
                    open = new PGradePeriod { Id = space.NewId(), StudentId = student.Id, Grade = student.Grade, From = student.JoinedAt };
                    space.GradePeriods.Add(open);
                }
                if (date < open.From) return Bad("تاريخ التخرج لازم يكون بعد بداية الصف الحالي");
                open.To = date;
                student.Graduated = true;
                student.Active = false;
                Log(space, $"سجلت تخرج {student.Name} من {student.Grade}");
                return Results.Ok(new { grade = student.Grade, from = date.ToString("yyyy-MM-dd") });
            })).RequireAuthorization();

        group.MapPost("/payment", (PaymentEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "payments", space =>
            {
                var student = space.Students.FirstOrDefault(s => s.Id == edit.StudentId);
                if (student is null) return NotFound("الطالب مش موجود");
                var month = Month(edit.Month, space.Month);
                // الدفعة على مجموعة معيّنة: الطالب اللي في ٣ مجموعات عليه ٣ اشتراكات مستقلة.
                var open = space.Charges.Where(c => c.StudentId == student.Id && c.Month == month).ToList();
                if (open.Count == 0) return Bad("مفيش اشتراك مفتوح للشهر ده. ولّد اشتراكات الشهر الأول.");
                var charge = edit.GroupId > 0
                    ? open.FirstOrDefault(c => c.GroupId == edit.GroupId)
                    : open.Count == 1 ? open[0] : null;
                if (charge is null)
                    return open.Count == 1
                        ? Bad("المجموعة دي مش عليها اشتراك في الشهر ده")
                        : Bad("اختار المجموعة اللي الدفعة عليها");
                var method = edit.Method is { Length: > 0 } m && Methods.Contains(m) ? m : "Cash";
                var (_, _, remaining, _) = Totals(charge);
                var amount = Math.Round(edit.Amount, 2);
                if (amount <= 0) return Bad("المبلغ لازم يكون أكبر من صفر");
                if (amount > remaining) return Bad($"الباقي على الاشتراك {remaining:0.##} ج.م بس");
                var note = Text(edit.Note, 120);
                charge.Payments.Add(new PPayment { Id = space.NewId(), Amount = amount, Method = method, PaidOn = space.Today, Note = note });
                var after = Totals(charge);
                var groupName = space.Groups.FirstOrDefault(g => g.Id == charge.GroupId)?.Name ?? "من غير مجموعة";
                Log(space, $"سجلت دفعة {amount:0.##} ج.م لـ {student.Name} · {groupName} ({MethodLabel(method)}) · الباقي {after.remaining:0.##} ج.م");
                return Results.Ok(new { paid = after.paid, remaining = after.remaining, status = StatusText(after.status), groupId = charge.GroupId, group = groupName });
            })).RequireAuthorization();

        group.MapPost("/generate", (GenerateEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "payments", space =>
            {
                var month = Month(edit.Month, space.Month);
                var created = 0;
                // اشتراك لكل مجموعة على حدة، بمصروفات المجموعة نفسها.
                foreach (var member in space.Members.DistinctBy(m => (m.StudentId, m.GroupId)))
                {
                    var student = space.Students.FirstOrDefault(s => s.Id == member.StudentId);
                    if (student is null || !student.Active) continue;
                    if (space.Charges.Any(c => c.StudentId == member.StudentId && c.GroupId == member.GroupId && c.Month == month)) continue;
                    var fee = space.Groups.FirstOrDefault(g => g.Id == member.GroupId)?.Fee ?? 0m;
                    if (fee <= 0) continue;
                    space.Charges.Add(new PCharge { Id = space.NewId(), StudentId = member.StudentId, GroupId = member.GroupId, Month = month, Amount = fee });
                    created++;
                }
                Log(space, $"ولّدت اشتراكات شهر {month:yyyy-MM} ({created} اشتراك مجموعة)");
                return Results.Ok(new { created });
            })).RequireAuthorization();

        group.MapPost("/attendance", (AttendanceEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "attendance", space =>
            {
                var target = space.Groups.FirstOrDefault(g => g.Id == edit.GroupId);
                if (target is null) return NotFound("المجموعة مش موجودة");
                if (edit.Rows is null || edit.Rows.Count == 0) return Bad("مفيش طلبة في المجموعة دي");
                if (!DateOnly.TryParse(edit.Date, out var day)) return Bad("التاريخ مش صحيح");
                if (day > space.Today) return Bad("مش ممكن تسجل حضور لتاريخ في المستقبل");
                var saved = 0;
                foreach (var row in edit.Rows)
                {
                    if (!Statuses.Contains(row.Status)) return Bad("حالة الحضور مش معروفة");
                    if (!space.Members.Any(m => m.GroupId == target.Id && m.StudentId == row.StudentId)) continue;
                    var record = space.Attendance.FirstOrDefault(a => a.GroupId == target.Id && a.StudentId == row.StudentId && a.Date == day);
                    if (record is null) space.Attendance.Add(new PAttendance { GroupId = target.Id, StudentId = row.StudentId, Date = day, Status = row.Status });
                    else record.Status = row.Status;
                    saved++;
                }
                Log(space, $"حفظت حضور {target.Name} يوم {day:dd/MM} ({saved} طالب)");
                return Results.Ok(new { saved });
            })).RequireAuthorization();

        group.MapPost("/draft", (DraftEdit edit, ClaimsPrincipal user, PracticeStore store) =>
            Write(user, store, "whatsapp", space =>
            {
                var to = Text(edit.To, 65);
                var text = Text(edit.Text, 200);
                if (string.IsNullOrEmpty(to) || string.IsNullOrEmpty(text)) return Bad("اكتب اسم المستلم ونص الرسالة");
                var existing = space.Outbox.FirstOrDefault(x => x.Id == edit.Id);
                if (existing is null)
                {
                    space.Outbox.Add(new Example(space.Outbox.Count + 1, to, text));
                    Log(space, $"جهزت مسودة واتساب لـ {to} (مش اتبعتت)");
                    return Results.Ok();
                }
                space.Outbox[space.Outbox.IndexOf(existing)] = new Example(existing.Id, to, text);
                Log(space, $"عدلت مسودة واتساب لـ {to} (مش اتبعتت)");
                return Results.Ok();
            })).RequireAuthorization();

        group.MapPost("/simple/{area}", (string area, SimpleEdit edit, ClaimsPrincipal user, PracticeStore store) =>
        {
            if (area is not ("branches" or "exams")) return Results.NotFound();
            return Write(user, store, area, space =>
            {
                var name = Text(edit.Name, 65);
                var detail = Text(edit.Detail, 140) ?? "";
                if (string.IsNullOrEmpty(name)) return Bad("اكتب الاسم");
                var list = area == "branches" ? space.Branches : space.Exams;
                var existing = list.FirstOrDefault(x => x.Id == edit.Id);
                if (existing is null)
                {
                    list.Add(new Example(list.Count + 1, name, detail));
                    Log(space, area == "branches" ? $"ضفت فرع: {name}" : $"ضفت سجل امتحان: {name}");
                    return Results.Ok();
                }
                list[list.IndexOf(existing)] = new Example(existing.Id, name, detail);
                Log(space, area == "branches" ? $"عدلت فرع: {name}" : $"عدلت سجل امتحان: {name}");
                return Results.Ok();
            });
        }).RequireAuthorization();

        group.MapPost("/delete", (DeleteEdit edit, ClaimsPrincipal user, PracticeStore store) =>
        {
            if (edit.Area is not { } area || !Editable.Contains(area)) return Results.BadRequest();
            return Write(user, store, area, space =>
            {
                switch (area)
                {
                    case "students":
                    {
                        var row = space.Students.FirstOrDefault(s => s.Id == edit.Id);
                        if (row is null) return Results.NotFound();
                        space.Students.Remove(row);
                        space.Members.RemoveAll(m => m.StudentId == row.Id);
                        space.Charges.RemoveAll(c => c.StudentId == row.Id);
                        space.Attendance.RemoveAll(a => a.StudentId == row.Id);
                        Log(space, $"مسحت الطالب: {row.Name}");
                        return Results.Ok();
                    }
                    case "groups":
                    {
                        var row = space.Groups.FirstOrDefault(g => g.Id == edit.Id);
                        if (row is null) return Results.NotFound();
                        space.Groups.Remove(row);
                        space.Members.RemoveAll(m => m.GroupId == row.Id);
                        space.Attendance.RemoveAll(a => a.GroupId == row.Id);
                        Log(space, $"مسحت المجموعة: {row.Name}");
                        return Results.Ok();
                    }
                    case "teachers":
                    {
                        var row = space.Teachers.FirstOrDefault(t => t.Id == edit.Id);
                        if (row is null) return Results.NotFound();
                        var onHim = space.Groups.Where(g => g.TeacherId == row.Id).ToList();
                        var removedGroups = new List<string>();
                        if (onHim.Count > 0)
                        {
                            // المدرس عليه مجموعات: لازم يتحدد مصيرهم قبل المسح.
                            // امسحهم معاه، أو سيبهم من غير مدرس، أو انقلهم لمدرس تاني.
                            var mode = edit.Mode ?? (edit.ReassignTo is null ? null : "reassign");
                            if (mode == "delete-groups")
                            {
                                foreach (var g in onHim)
                                {
                                    space.Groups.Remove(g);
                                    space.Members.RemoveAll(m => m.GroupId == g.Id);
                                    space.Attendance.RemoveAll(a => a.GroupId == g.Id);
                                    removedGroups.Add(g.Name);
                                }
                                Log(space, $"مسحت {removedGroups.Count} مجموعة مع المدرس {row.Name}");
                            }
                            else if (mode == "keep-groups")
                            {
                                foreach (var g in onHim) g.TeacherId = 0;
                                Log(space, $"سابت {onHim.Count} مجموعة من غير مدرس بعد مسح {row.Name}");
                            }
                            else if (mode == "reassign")
                            {
                                var target = edit.ReassignTo is { } targetId && targetId != row.Id
                                    ? space.Teachers.FirstOrDefault(t => t.Id == targetId)
                                    : null;
                                if (target is null) return Bad("اختار مدرس تاني تتنقل له المجموعات");
                                foreach (var g in onHim) g.TeacherId = target.Id;
                                Log(space, $"نقلت {onHim.Count} مجموعة من {row.Name} إلى {target.Name}");
                            }
                            else
                            {
                                return Bad(onHim.Count == 1
                                    ? "المدرس ده عليه مجموعة واحدة. اختار تمسحها معاه ولا تسيبها من غير مدرس."
                                    : $"المدرس ده عليه {onHim.Count} مجموعات. اختار تمسحهم معاه ولا تسيبهم من غير مدرس.");
                            }
                        }
                        space.Teachers.Remove(row);
                        Log(space, $"مسحت المدرس: {row.Name}");
                        return Results.Ok(new { removedGroups });
                    }
                    default:
                    {
                        var list = area switch { "branches" => space.Branches, "exams" => space.Exams, _ => space.Outbox };
                        var row = list.FirstOrDefault(x => x.Id == edit.Id);
                        if (row is null) return Results.NotFound();
                        list.Remove(row);
                        Log(space, $"مسحت سجل من {area}: {row.Name}");
                        return Results.Ok();
                    }
                }
            });
        }).RequireAuthorization();

        group.MapPost("/preferences", (PreferencesEdit edit, ClaimsPrincipal user, PracticeStore store) =>
        {
            if (Resolve(user, store) is not { } found) return Results.Unauthorized();
            var (space, role) = found;
            if (role != "Manager") return Results.Json(new { message = "التخصيص متاح لدور المدير" }, statusCode: 403);
            lock (space.Gate)
            {
                var name = Text(edit.CentreName, 60);
                if (name is null) return Bad("اسم السنتر طويل. خليه أقل من ٦٠ حرف.");
                if (name.Length > 0) space.Prefs.CentreName = name;
                if (edit.Pages is { } pages)
                {
                    var chosen = pages.Where(p => Pages.Contains(p)).ToHashSet();
                    if (chosen.Count == 0) return Bad("اختار صفحة واحدة على الأقل");
                    space.Prefs.Pages.Clear();
                    foreach (var page in chosen) space.Prefs.Pages.Add(page);
                }
                if (edit.PrimaryColor is { Length: > 0 } primary)
                {
                    if (Hex(primary) is not { } primaryHex) return Bad("اللون الأساسي مش صالح. اختار لون من خانة اللون أو اكتبه زي ‎#0d9488.");
                    space.Prefs.PrimaryColor = primaryHex;
                }
                if (edit.ButtonColor is { Length: > 0 } button)
                {
                    if (Hex(button) is not { } buttonHex) return Bad("لون الأزرار مش صالح. اختار لون من خانة اللون أو اكتبه زي ‎#0f766e.");
                    space.Prefs.ButtonColor = buttonHex;
                }
                if (edit.Font is { Length: > 0 } font)
                {
                    if (!Fonts.Contains(font)) return Bad("الخط المطلوب مش موجود.");
                    space.Prefs.Font = font;
                }
                Log(space, "حفظت تخصيص العرض: الاسم والصفحات والألوان والخط");
                return Results.Ok(new
                {
                    centreName = space.Prefs.CentreName ?? "",
                    pages = space.Prefs.Pages.Order().ToArray(),
                    primaryColor = space.Prefs.PrimaryColor,
                    buttonColor = space.Prefs.ButtonColor,
                    font = space.Prefs.Font
                });
            }
        }).RequireAuthorization();

        group.MapPost("/flag", (FlagEdit edit, ClaimsPrincipal user, PracticeStore store) =>
        {
            if (Resolve(user, store) is not { } found) return Results.Unauthorized();
            var (space, role) = found;
            if (role != "Manager") return Results.Json(new { message = "التخصيص متاح لدور المدير" }, statusCode: 403);
            if (edit.Key is not ("branches" or "exams" or "whatsapp" or "payments" or "teachers" or "portal")) return Results.BadRequest();
            lock (space.Gate)
            {
                if (edit.On) space.Flags.Add(edit.Key); else space.Flags.Remove(edit.Key);
                Log(space, $"{(edit.On ? "شغلت" : "قفلت")} {FlagLabel(edit.Key)}");
                return Results.Ok(new { flags = space.Flags.Order().ToArray() });
            }
        }).RequireAuthorization();
    }

    private static (Space Space, string Role)? Resolve(ClaimsPrincipal user, PracticeStore store)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = user.FindFirstValue(ClaimTypes.Role);
        if (id is null || role is null) return null;
        var space = store.Get(id);
        return space is null ? null : (space, role);
    }

    /// <summary>المدير كل حاجة، الاستقبال الطلبة والمدفوعات والحضور، ولي الأمر قراءة بس.</summary>
    private static bool Allowed(string role, string area) => role switch
    {
        "Manager" => true,
        "Reception" => area is "students" or "payments" or "attendance" or "whatsapp",
        _ => false
    };

    private static IResult Write(ClaimsPrincipal user, PracticeStore store, string area, Func<Space, IResult> run)
    {
        if (Resolve(user, store) is not { } found) return Results.Unauthorized();
        var (space, role) = found;
        if (!Allowed(role, area)) return Results.Json(new { message = "الدور الحالي مش مسموح له بالتعديل هنا" }, statusCode: 403);
        if (area is not ("students" or "groups" or "attendance") && !space.Flags.Contains(area))
            return Results.Json(new { message = "الميزة دي مقفولة في جلسة التجربة" }, statusCode: 403);
        lock (space.Gate) return run(space);
    }

    private static bool SameGrade(string? student, string? group) =>
        string.Equals((student ?? "").Trim(), (group ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool SameName(string? a, string? b) =>
        string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>رسالة واضحة للصف أو المادة اللي عليها طلبة أو مجموعات، بالعدد.</summary>
    private static string UsedMessage(bool grade, int students, int groups)
    {
        var parts = new List<string>();
        if (students == 1) parts.Add("طالب واحد");
        else if (students > 1) parts.Add($"{students} طلبة");
        if (groups == 1) parts.Add("مجموعة واحدة");
        else if (groups > 1) parts.Add($"{groups} مجموعات");
        var counts = string.Join(" و", parts);
        return grade
            ? $"الصف ده عليه {counts}. انقل الطلبة والمجموعات منه الأول وبعدين امسحه."
            : $"المادة دي عليها {counts}. انقل المجموعات منها الأول وبعدين امسحها.";
    }

    private static IResult Bad(string message) => Results.BadRequest(new { message });

    /// <summary>يقبل اللون بالشكل #abc أو #aabbcc ويرجّعه #aabbcc صغير، وأي حاجة تانية بترجع null.</summary>
    private static string? Hex(string value)
    {
        var text = value.Trim().ToLowerInvariant();
        if (!text.StartsWith('#')) text = "#" + text;
        if (text.Length == 4) text = $"#{text[1]}{text[1]}{text[2]}{text[2]}{text[3]}{text[3]}";
        return Colour.IsMatch(text) ? text : null;
    }
    private static IResult NotFound(string message) => Results.NotFound(new { message });

    private static string? Text(string? value, int max)
    {
        var text = (value ?? "").Trim();
        return text.Length > max ? null : text;
    }

    private static string? Digits(string? value)
    {
        var text = new string((value ?? "").Where(char.IsDigit).ToArray());
        if (text.Length == 0) return "";
        return text.Length is >= 8 and <= 15 ? text : null;
    }

    private static DateOnly Month(string? value, DateOnly fallback) =>
        DateOnly.TryParse(value, out var parsed) ? new DateOnly(parsed.Year, parsed.Month, 1) : fallback;

    private static (decimal net, decimal paid, decimal remaining, string status) Totals(PCharge charge)
    {
        var net = charge.Amount - charge.Discount;
        var paid = charge.Payments.Sum(p => p.Amount);
        var remaining = Math.Max(0, net - paid);
        var status = remaining <= 0 ? "paid" : paid > 0 ? "partial" : "unpaid";
        return (net, paid, remaining, status);
    }

    private static string StatusText(string status) => status switch
    {
        "paid" => "مدفوع",
        "partial" => "متأخر جزئياً",
        _ => "غير مدفوع"
    };

    private static string MethodLabel(string method) => method switch
    {
        "Wallet" => "محفظة إلكترونية",
        "Bank" => "تحويل بنكي",
        _ => "كاش"
    };

    private static string FlagLabel(string key) => key switch
    {
        "branches" => "الفروع",
        "exams" => "الامتحانات والدرجات",
        "whatsapp" => "رسائل واتساب",
        "payments" => "المدفوعات",
        "teachers" => "حسابات المدرسين",
        "portal" => "بوابة ولي الأمر",
        _ => key
    };

    private static void Log(Space space, string text)
    {
        space.Activity.Insert(0, new PActivity { At = DateTime.Now.ToString("HH:mm"), Text = text });
        if (space.Activity.Count > 40) space.Activity.RemoveRange(40, space.Activity.Count - 40);
    }

    private static object State(Space space, string role)
    {
        var guardian = role == "Guardian";
        var visible = guardian ? space.Students.Take(1).ToList() : space.Students.ToList();
        var visibleIds = visible.Select(s => s.Id).ToHashSet();

        var can = new Dictionary<string, bool>();
        foreach (var area in Editable)
            can[area] = Allowed(role, area) && (area is "students" or "groups" or "attendance" || space.Flags.Contains(area));
        can["flags"] = role == "Manager";

        var students = visible.Select(s =>
        {
            var charges = space.Charges.Where(c => c.StudentId == s.Id).ToList();
            var openNow = charges.Where(c => c.Month == space.Month).ToList();
            var monthly = space.Members.Where(m => m.StudentId == s.Id)
                .Select(m => space.Groups.FirstOrDefault(g => g.Id == m.GroupId)).Where(g => g is not null)
                .Sum(g => g!.Fee);
            return new
            {
                id = s.Id, name = s.Name, grade = s.Grade, guardianName = s.GuardianName, guardianPhone = s.GuardianPhone,
                phone = s.Phone ?? "", isActive = s.Active, joinedAt = s.JoinedAt.ToString("yyyy-MM-dd"),
                gradeSince = space.GradePeriods.Where(p => p.StudentId == s.Id && p.To is null).Select(p => p.From.ToString("yyyy-MM-dd")).FirstOrDefault(),
                graduated = s.Graduated,
                gradeHistory = space.GradePeriods.Where(p => p.StudentId == s.Id).OrderBy(p => p.From)
                    .Select(p => new { grade = p.Grade, from = p.From.ToString("yyyy-MM-dd"), to = p.To?.ToString("yyyy-MM-dd") }).ToArray(),
                groups = space.Members.Where(m => m.StudentId == s.Id)
                    .Select(m => space.Groups.FirstOrDefault(g => g.Id == m.GroupId)?.Name ?? "")
                    .Where(n => n.Length > 0).ToArray(),
                monthlyTotal = monthly,
                // الدفع لكل مجموعة: القايمة بتجمع الشهر كله، وتحته حالة كل مجموعة لوحدها.
                unpaidMonths = charges.Where(c => Totals(c).remaining > 0).Select(c => c.Month).Distinct().Count(),
                due = openNow.Sum(c => Totals(c).net),
                paid = openNow.Sum(c => Totals(c).paid),
                remaining = openNow.Sum(c => Totals(c).remaining),
                status = openNow.Count == 0 ? "none"
                    : openNow.All(c => Totals(c).remaining <= 0) ? "paid"
                    : openNow.Any(c => Totals(c).paid > 0) ? "partial" : "unpaid",
                statusText = openNow.Count == 0 ? "مفيش اشتراك" : StatusText(openNow.All(c => Totals(c).remaining <= 0) ? "paid" : openNow.Any(c => Totals(c).paid > 0) ? "partial" : "unpaid"),
                charges = openNow.Select(c =>
                {
                    var t = Totals(c);
                    return new
                    {
                        groupId = c.GroupId,
                        group = space.Groups.FirstOrDefault(g => g.Id == c.GroupId)?.Name ?? "من غير مجموعة",
                        amount = t.net, paid = t.paid, remaining = t.remaining,
                        status = t.status, statusText = StatusText(t.status)
                    };
                }).ToArray()
            };
        }).ToArray();

        var groupIds = guardian ? space.Members.Where(m => visibleIds.Contains(m.StudentId)).Select(m => m.GroupId).ToHashSet() : null;
        var groups = space.Groups.Where(g => groupIds is null || groupIds.Contains(g.Id)).Select(g => new
        {
            id = g.Id, name = g.Name, subject = g.Subject, grade = g.Grade, teacherId = g.TeacherId,
            teacher = space.Teachers.FirstOrDefault(t => t.Id == g.TeacherId)?.Name ?? "من غير مدرس",
            teacherPhone = space.Teachers.FirstOrDefault(t => t.Id == g.TeacherId)?.Phone ?? "",
            days = g.Days, time = g.Time, room = g.Room, monthlyFee = g.Fee, isActive = g.Active,
            studentCount = space.Members.Count(m => m.GroupId == g.Id),
            students = space.Members.Where(m => m.GroupId == g.Id)
                .Select(m => space.Students.FirstOrDefault(s => s.Id == m.StudentId))
                .Where(s => s is not null)
                .Select(s => new { id = s!.Id, name = s.Name, guardianPhone = s.GuardianPhone }).ToArray()
        }).ToArray();

        var teachers = new List<object>();
        if (!guardian)
        {
            foreach (var t in space.Teachers)
            {
                teachers.Add(new
                {
                    id = t.Id, name = t.Name, phone = t.Phone, specialty = t.Specialty, isActive = t.Active,
                    groupCount = space.Groups.Count(g => g.TeacherId == t.Id),
                    // عدد الطلبة اللي المدرس ده بيدرّسهم فعلاً، مش مجموع أعداد المجموعات.
                    studentCount = space.Members
                        .Where(m => space.Groups.Any(g => g.Id == m.GroupId && g.TeacherId == t.Id))
                        .Select(m => m.StudentId).Distinct().Count(),
                    groups = space.Groups.Where(g => g.TeacherId == t.Id)
                        .Select(g => new { id = g.Id, name = g.Name, studentCount = space.Members.Count(m => m.GroupId == g.Id) })
                        .ToArray()
                });
            }
        }

        return new
        {
            role, today = space.Today.ToString("yyyy-MM-dd"), month = space.Month.ToString("yyyy-MM"),
            prefs = new
            {
                centreName = space.Prefs.CentreName ?? "",
                pages = space.Prefs.Pages.Order().ToArray(),
                primaryColor = space.Prefs.PrimaryColor,
                buttonColor = space.Prefs.ButtonColor,
                font = space.Prefs.Font
            },
            flags = space.Flags.Order().ToArray(),
            can,
            subjects = space.Subjects.ToArray(),
            grades = space.GradeLadder.ToArray(),
            gradeLadder = space.GradeLadder.ToArray(),
            students,
            groups,
            teachers,
            branches = space.Branches.ToArray(),
            exams = space.Exams.ToArray(),
            whatsapp = space.Outbox.ToArray(),
            activity = guardian ? Array.Empty<object>() : space.Activity.Take(15).Cast<object>().ToArray()
        };
    }

    private static object Billing(Space space, DateOnly month, string role)
    {
        var guardian = role == "Guardian";
        var only = guardian ? space.Students.Take(1).Select(s => s.Id).ToHashSet() : null;
        var rows = space.Charges.Where(c => c.Month == month && (only is null || only.Contains(c.StudentId)))
            .OrderBy(c => Totals(c).status)
            .ThenBy(c => space.Students.FirstOrDefault(s => s.Id == c.StudentId)?.Name)
            .ThenBy(c => space.Groups.FirstOrDefault(g => g.Id == c.GroupId)?.Name)
            .Select(c =>
            {
                var t = Totals(c);
                var student = space.Students.FirstOrDefault(s => s.Id == c.StudentId);
                return new
                {
                    id = c.Id, studentId = c.StudentId, student = student?.Name ?? "", grade = student?.Grade ?? "",
                    groupId = c.GroupId,
                    group = space.Groups.FirstOrDefault(g => g.Id == c.GroupId)?.Name ?? "من غير مجموعة",
                    amount = c.Amount, discount = c.Discount, paid = t.paid, remaining = t.remaining,
                    status = StatusText(t.status),
                    lastPaymentOn = c.Payments.Count == 0 ? null : c.Payments.Max(p => p.PaidOn).ToString("yyyy-MM-dd"),
                    payments = c.Payments.OrderByDescending(p => p.Id).Select(p => new
                    {
                        id = p.Id, amount = p.Amount, method = MethodLabel(p.Method), paidOn = p.PaidOn.ToString("yyyy-MM-dd"), note = p.Note ?? ""
                    }).ToArray()
                };
            }).ToArray();

        return new
        {
            month = month.ToString("yyyy-MM"),
            expected = rows.Sum(r => r.amount - r.discount),
            collected = rows.Sum(r => r.paid),
            outstanding = rows.Sum(r => r.remaining),
            paidCount = rows.Count(r => r.status == "مدفوع"),
            partialCount = rows.Count(r => r.status == "متأخر جزئياً"),
            unpaidCount = rows.Count(r => r.status == "غير مدفوع"),
            rows
        };
    }

    private static object Report(Space space, DateOnly month, string role)
    {
        var guardian = role == "Guardian";
        var only = guardian ? space.Students.Take(1).Select(s => s.Id).ToHashSet() : null;
        var monthEnd = month.AddMonths(1);
        var charges = space.Charges.Where(c => c.Month == month && (only is null || only.Contains(c.StudentId))).ToList();
        var attendance = space.Attendance.Where(a => a.Date >= month && a.Date < monthEnd && (only is null || only.Contains(a.StudentId))).ToList();

        var expected = charges.Sum(c => Totals(c).net);
        var collected = charges.Sum(c => Totals(c).paid);
        var outstanding = charges.Sum(c => Totals(c).remaining);
        var rate = expected == 0 ? 0 : Math.Round((double)(collected / expected) * 100, 1);

        var groups = space.Groups.Where(g => !guardian || space.Members.Any(m => m.GroupId == g.Id && only!.Contains(m.StudentId))).ToList();
        var feeByGroup = groups.ToDictionary(g => g.Id, g => g.Fee);
        var groupsByStudent = space.Members.Where(m => only is null || only.Contains(m.StudentId))
            .GroupBy(m => m.StudentId).ToDictionary(k => k.Key, v => v.Select(m => m.GroupId).Distinct().Order().ToArray());
        var groupTotals = new Dictionary<int, (decimal Paid, decimal Remaining)>();
        foreach (var charge in charges)
        {
            var t = Totals(charge);
            // كل اشتراك مربوط بمجموعته، فالمبلغ بيتحسب على المجموعة على طول.
            if (charge.GroupId != 0 && feeByGroup.ContainsKey(charge.GroupId))
            {
                var direct = groupTotals.GetValueOrDefault(charge.GroupId);
                groupTotals[charge.GroupId] = (direct.Paid + t.paid, direct.Remaining + t.remaining);
                continue;
            }
            if (!groupsByStudent.TryGetValue(charge.StudentId, out var ids)) continue;
            var paidShares = Allocate(t.paid, ids, feeByGroup);
            var debtShares = Allocate(t.remaining, ids, feeByGroup);
            for (var i = 0; i < ids.Length; i++)
            {
                var total = groupTotals.GetValueOrDefault(ids[i]);
                groupTotals[ids[i]] = (total.Paid + paidShares[i], total.Remaining + debtShares[i]);
            }
        }

        var attendanceByGroup = attendance.ToLookup(a => a.GroupId);
        var byGroup = groups.Select(g =>
        {
            var total = groupTotals.GetValueOrDefault(g.Id);
            var rows = attendanceByGroup[g.Id].ToList();
            return new
            {
                groupId = g.Id, name = g.Name, teacher = space.Teachers.FirstOrDefault(t => t.Id == g.TeacherId)?.Name ?? "من غير مدرس",
                students = space.Members.Count(m => m.GroupId == g.Id),
                expected = total.Paid + total.Remaining, collected = total.Paid, outstanding = total.Remaining,
                attendanceRate = Rate(rows)
            };
        }).ToArray();

        var names = space.Students.ToDictionary(s => s.Id);
        var absentees = attendance.Where(a => a.Status == "Absent")
            .GroupBy(a => a.StudentId)
            .Select(g => new
            {
                studentId = g.Key, student = names.GetValueOrDefault(g.Key)?.Name ?? "",
                group = space.Groups.FirstOrDefault(gr => gr.Id == g.First().GroupId)?.Name ?? "",
                absences = g.Count(), guardianPhone = names.GetValueOrDefault(g.Key)?.GuardianPhone ?? ""
            })
            .OrderByDescending(x => x.absences).Take(5).ToArray();

        var methods = charges.SelectMany(c => c.Payments).GroupBy(p => p.Method)
            .Select(g => new { method = MethodLabel(g.Key), total = g.Sum(p => p.Amount) })
            .OrderByDescending(x => x.total).ToArray();

        return new
        {
            month = month.ToString("yyyy-MM"), centreName = space.Prefs.CentreName ?? "",
            expected, collected, outstanding, collectionRate = rate,
            studentsCount = charges.Count, activeGroups = groups.Count,
            newStudents = space.Students.Count(s => s.JoinedAt >= month && s.JoinedAt < monthEnd),
            attendance = new
            {
                sessions = attendance.Select(a => new { a.GroupId, a.Date }).Distinct().Count(),
                records = attendance.Count,
                present = attendance.Count(a => a.Status == "Present"),
                absent = attendance.Count(a => a.Status == "Absent"),
                late = attendance.Count(a => a.Status == "Late"),
                excused = attendance.Count(a => a.Status == "Excused"),
                rate = Rate(attendance)
            },
            byGroup,
            topAbsentees = absentees,
            byMethod = methods
        };
    }

    private static object Detail(Space space, PStudent student)
    {
        var members = space.Members.Where(m => m.StudentId == student.Id)
            .Select(m => space.Groups.FirstOrDefault(g => g.Id == m.GroupId)).Where(g => g is not null).ToList();
        var charges = space.Charges.Where(c => c.StudentId == student.Id).OrderByDescending(c => c.Month).ToList();
        var attendance = space.Attendance.Where(a => a.StudentId == student.Id).ToList();
        var total = attendance.Count;
        var present = attendance.Count(a => a.Status == "Present");
        var late = attendance.Count(a => a.Status == "Late");
        return new
        {
            id = student.Id, name = student.Name, grade = student.Grade, guardianName = student.GuardianName,
            guardianPhone = student.GuardianPhone, phone = student.Phone ?? "", isActive = student.Active,
            joinedAt = student.JoinedAt.ToString("yyyy-MM-dd"), notes = (string?)null,
            groups = members.Select(g => new
            {
                groupId = g!.Id, name = g.Name, teacher = space.Teachers.FirstOrDefault(t => t.Id == g.TeacherId)?.Name ?? "من غير مدرس",
                days = g.Days, time = g.Time, monthlyFee = g.Fee
            }).ToArray(),
            months = charges.Select(c =>
            {
                var t = Totals(c);
                return new { month = c.Month.ToString("yyyy-MM-dd"), group = space.Groups.FirstOrDefault(g => g.Id == c.GroupId)?.Name ?? "من غير مجموعة", amount = t.net, paid = t.paid, remaining = t.remaining, status = StatusText(t.status) };
            }).ToArray(),
            attendance = new
            {
                sessions = total, present,
                absent = attendance.Count(a => a.Status == "Absent"), late,
                excused = attendance.Count(a => a.Status == "Excused"),
                rate = total == 0 ? 0 : Math.Round((present + late) * 100.0 / total, 1)
            }
        };
    }

    private static object Sheet(Space space, int groupId, string? date)
    {
        var group = space.Groups.FirstOrDefault(g => g.Id == groupId) ?? space.Groups.FirstOrDefault();
        if (group is null)
            return new { groupId = 0, groupName = "", date = space.Today.ToString("yyyy-MM-dd"), rows = Array.Empty<object>(), recentDates = Array.Empty<string>() };

        var day = DateOnly.TryParse(date, out var parsed) ? parsed
            : space.Attendance.Where(a => a.GroupId == group.Id).Select(a => a.Date).DefaultIfEmpty(space.Today).Max();
        var saved = space.Attendance.Where(a => a.GroupId == group.Id && a.Date == day).ToDictionary(a => a.StudentId, a => a.Status);
        var rows = space.Members.Where(m => m.GroupId == group.Id)
            .Select(m => space.Students.FirstOrDefault(s => s.Id == m.StudentId))
            .Where(s => s is not null && s.Active)
            .OrderBy(s => s!.Name)
            .Select(s => new
            {
                studentId = s!.Id, name = s.Name, guardianPhone = s.GuardianPhone,
                status = saved.TryGetValue(s.Id, out var status) ? status : (string?)null, note = (string?)null
            }).ToArray();

        return new
        {
            groupId = group.Id, groupName = group.Name, date = day.ToString("yyyy-MM-dd"), rows,
            recentDates = space.Attendance.Where(a => a.GroupId == group.Id).Select(a => a.Date.ToString("yyyy-MM-dd"))
                .Distinct().OrderDescending().Take(12).ToArray()
        };
    }

    private static double Rate(IReadOnlyCollection<PAttendance> rows)
    {
        if (rows.Count == 0) return 0;
        var attended = rows.Count(a => a.Status is "Present" or "Late");
        return Math.Round(attended * 100.0 / rows.Count, 1);
    }

    // Spread rounding piasters by largest remainder, so group rows still sum to the ledger.
    private static decimal[] Allocate(decimal amount, int[] ids, IReadOnlyDictionary<int, decimal> fees)
    {
        var weights = ids.Select(id => Math.Max(0m, fees.GetValueOrDefault(id))).ToArray();
        var total = weights.Sum();
        var shares = weights.Select(w => total == 0 ? amount * 100m / ids.Length : amount * 100m * w / total).ToArray();
        var cents = shares.Select(decimal.Floor).ToArray();
        var left = (int)(amount * 100m - cents.Sum());
        foreach (var i in Enumerable.Range(0, ids.Length).OrderByDescending(i => shares[i] - cents[i]).Take(Math.Max(0, left))) cents[i]++;
        return cents.Select(c => c / 100m).ToArray();
    }
}
