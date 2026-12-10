namespace LessonCentre.Api.Domain;

/// <summary>
/// كل جدول بيخص سنتر معيّن لازم يبقى فيه CentreId.
/// ده المفتاح اللي بيخلي نفس الكود يخدم أي عدد من السناتر.
/// </summary>
public interface ITenantEntity
{
    int CentreId { get; set; }
}

public class Centre
{
    public int Id { get; set; }
    public string Slug { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string Currency { get; set; } = "EGP";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Setting> Settings { get; set; } = new();
    public List<FeatureFlag> FeatureFlags { get; set; } = new();
}

public class Setting : ITenantEntity
{
    public int Id { get; set; }
    public int CentreId { get; set; }
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}

/// <summary>
/// مفاتيح التشغيل: نفس النظام يخدم سنتر دروس أو عيادة، والفرق في الفلاجز.
/// </summary>
public class FeatureFlag : ITenantEntity
{
    public int Id { get; set; }
    public int CentreId { get; set; }
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public bool Enabled { get; set; }
}

// المواد والصفوف عامة لكل السناتر (مش عليها CentreId).
public class Subject
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Grade
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Order { get; set; }
}

public class Teacher : ITenantEntity
{
    public int Id { get; set; }
    public int CentreId { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Specialty { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Student : ITenantEntity
{
    public int Id { get; set; }
    public int CentreId { get; set; }
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string GuardianName { get; set; } = "";
    public string GuardianPhone { get; set; } = "";
    public int GradeId { get; set; }
    public Grade? Grade { get; set; }
    public DateOnly JoinedAt { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
}

public class Group : ITenantEntity
{
    public int Id { get; set; }
    public int CentreId { get; set; }
    public string Name { get; set; } = "";
    public int SubjectId { get; set; }
    public Subject? Subject { get; set; }
    public int GradeId { get; set; }
    public Grade? Grade { get; set; }
    public int TeacherId { get; set; }
    public Teacher? Teacher { get; set; }
    public decimal MonthlyFee { get; set; }
    public string Days { get; set; } = "";
    public string Time { get; set; } = "";
    public string? Room { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Enrollment : ITenantEntity
{
    public int Id { get; set; }
    public int CentreId { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public int GroupId { get; set; }
    public Group? Group { get; set; }
    public DateOnly JoinedAt { get; set; }
    public DateOnly? LeftAt { get; set; }
}

public enum AttendanceStatus
{
    Present = 1,
    Absent = 2,
    Late = 3,
    Excused = 4
}

public class Attendance : ITenantEntity
{
    public int Id { get; set; }
    public int CentreId { get; set; }
    public int GroupId { get; set; }
    public Group? Group { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public DateOnly Date { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Note { get; set; }
}

public enum SubscriptionStatus
{
    Unpaid = 0,
    Partial = 1,
    Paid = 2
}

public class Subscription : ITenantEntity
{
    public int Id { get; set; }
    public int CentreId { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    // كل اشتراك بقى على مجموعة معيّنة: الطالب اللي في ٣ مجموعات عليه ٣ اشتراكات في الشهر.
    public int GroupId { get; set; }
    public Group? Group { get; set; }
    public DateOnly Month { get; set; }
    public decimal Amount { get; set; }
    public decimal Discount { get; set; }
    public SubscriptionStatus Status { get; set; }
    public DateOnly? DueDate { get; set; }
    public List<Payment> Payments { get; set; } = new();

    public decimal Net => Amount - Discount;
    public decimal Paid => Payments.Sum(p => p.Amount);
    public decimal Remaining => Math.Max(0, Net - Paid);
}

public enum PaymentMethod
{
    Cash = 1,
    Wallet = 2,
    Bank = 3
}

public class Payment : ITenantEntity
{
    public int Id { get; set; }
    public int CentreId { get; set; }
    public int SubscriptionId { get; set; }
    public Subscription? Subscription { get; set; }
    public decimal Amount { get; set; }
    public DateOnly PaidOn { get; set; }
    public PaymentMethod Method { get; set; }
    public string? Note { get; set; }
    public string? RecordedBy { get; set; }
}
