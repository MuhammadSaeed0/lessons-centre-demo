using LessonCentre.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Data;

public class AppDbContext : DbContext
{
    private readonly ITenantProvider _tenant;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantProvider tenant) : base(options)
    {
        _tenant = tenant;
    }

    /// <summary>السنتر الحالي (من الدومين الفرعي أو السنتر الافتراضي).</summary>
    public int CurrentCentreId => _tenant.CentreId;

    public DbSet<Centre> Centres => Set<Centre>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // فلتر واحد على كل جدول تابع لسنتر: الاستعلام مايشوفش غير بيانات السنتر الحالي.
        b.Entity<Setting>().HasQueryFilter(e => e.CentreId == _tenant.CentreId);
        b.Entity<FeatureFlag>().HasQueryFilter(e => e.CentreId == _tenant.CentreId);
        b.Entity<Teacher>().HasQueryFilter(e => e.CentreId == _tenant.CentreId);
        b.Entity<Student>().HasQueryFilter(e => e.CentreId == _tenant.CentreId);
        b.Entity<Group>().HasQueryFilter(e => e.CentreId == _tenant.CentreId);
        b.Entity<Enrollment>().HasQueryFilter(e => e.CentreId == _tenant.CentreId);
        b.Entity<Attendance>().HasQueryFilter(e => e.CentreId == _tenant.CentreId);
        b.Entity<Subscription>().HasQueryFilter(e => e.CentreId == _tenant.CentreId);
        b.Entity<Payment>().HasQueryFilter(e => e.CentreId == _tenant.CentreId);

        b.Entity<Centre>().HasIndex(x => x.Slug).IsUnique();
        b.Entity<Setting>().HasIndex(x => new { x.CentreId, x.Key }).IsUnique();
        b.Entity<FeatureFlag>().HasIndex(x => new { x.CentreId, x.Key }).IsUnique();
        b.Entity<Enrollment>().HasIndex(x => new { x.CentreId, x.StudentId, x.GroupId });
        b.Entity<Attendance>().HasIndex(x => new { x.CentreId, x.GroupId, x.StudentId, x.Date }).IsUnique();
        b.Entity<Subscription>().HasIndex(x => new { x.CentreId, x.StudentId, x.GroupId, x.Month }).IsUnique();

        b.Entity<Subscription>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Subscription>().Property(x => x.Discount).HasPrecision(18, 2);
        b.Entity<Payment>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Group>().Property(x => x.MonthlyFee).HasPrecision(18, 2);

        b.Entity<Subscription>().Ignore(x => x.Net).Ignore(x => x.Paid).Ignore(x => x.Remaining);

        b.Entity<Group>()
            .HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Group>()
            .HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Group>()
            .HasOne(x => x.Grade).WithMany().HasForeignKey(x => x.GradeId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Student>()
            .HasOne(x => x.Grade).WithMany().HasForeignKey(x => x.GradeId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Payment>()
            .HasOne(x => x.Subscription).WithMany(x => x.Payments).HasForeignKey(x => x.SubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<Attendance>()
            .HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public override int SaveChanges()
    {
        StampTenant();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTenant();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// أي صف جديد بياخد السنتر الحالي تلقائيًا، عشان محدش ينسى يحطه.
    /// </summary>
    private void StampTenant()
    {
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.CentreId == 0)
            {
                entry.Entity.CentreId = _tenant.CentreId;
            }
        }
    }
}
