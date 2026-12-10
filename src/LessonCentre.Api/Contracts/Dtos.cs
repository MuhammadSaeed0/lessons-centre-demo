using LessonCentre.Api.Domain;

namespace LessonCentre.Api.Contracts;

public record CentreDto(
    int Id,
    string Name,
    string Slug,
    string? Phone,
    string? Address,
    string Currency,
    DateOnly Today,
    IReadOnlyList<FeatureFlagDto> Features);

public record FeatureFlagDto(string Key, string Label, bool Enabled);

public record BrandRequest(string Name);

public record StudentListItemDto(
    int Id,
    string Name,
    string Grade,
    IReadOnlyList<string> Groups,
    string GuardianName,
    string GuardianPhone,
    string? Phone,
    bool IsActive,
    DateOnly JoinedAt,
    decimal MonthlyTotal,
    int UnpaidMonths);

public record StudentDetailDto(
    int Id,
    string Name,
    string Grade,
    string GuardianName,
    string GuardianPhone,
    string? Phone,
    bool IsActive,
    DateOnly JoinedAt,
    string? Notes,
    IReadOnlyList<StudentGroupDto> Groups,
    IReadOnlyList<StudentMonthDto> Months,
    AttendanceSummaryDto Attendance);

public record StudentGroupDto(int GroupId, string Name, string Teacher, string Days, string Time, decimal MonthlyFee);

public record StudentMonthDto(DateOnly Month, string Group, decimal Amount, decimal Paid, decimal Remaining, string Status);

public record AttendanceSummaryDto(int Sessions, int Present, int Absent, int Late, int Excused, double Rate);

public record GroupDto(
    int Id,
    string Name,
    string Subject,
    string Grade,
    string Teacher,
    string TeacherPhone,
    string Days,
    string Time,
    string? Room,
    decimal MonthlyFee,
    int StudentCount,
    bool IsActive);

public record GroupRosterDto(GroupDto Group, IReadOnlyList<RosterStudentDto> Students);

public record RosterStudentDto(int StudentId, string Name, string? Phone, AttendanceStatus? Status);

public record AttendanceSheetDto(
    int GroupId,
    string GroupName,
    DateOnly Date,
    IReadOnlyList<AttendanceRowDto> Rows,
    IReadOnlyList<DateOnly> RecentDates);

public record AttendanceRowDto(int StudentId, string Name, string GuardianPhone, AttendanceStatus? Status, string? Note);

public record AttendanceSaveRequest(int GroupId, DateOnly Date, IReadOnlyList<AttendanceSaveRow> Rows);

public record AttendanceSaveRow(int StudentId, AttendanceStatus Status, string? Note);

public record SubscriptionRowDto(
    int Id,
    int StudentId,
    string Student,
    string Grade,
    int GroupId,
    string Group,
    decimal Amount,
    decimal Discount,
    decimal Paid,
    decimal Remaining,
    string Status,
    DateOnly? LastPaymentOn);

public record BillingMonthDto(
    DateOnly Month,
    decimal Expected,
    decimal Collected,
    decimal Outstanding,
    int PaidCount,
    int PartialCount,
    int UnpaidCount,
    IReadOnlyList<SubscriptionRowDto> Rows);

public record PaymentRequest(int SubscriptionId, decimal Amount, PaymentMethod Method, string? Note, string? RecordedBy);

public record PaymentResultDto(int PaymentId, int SubscriptionId, string Status, decimal Paid, decimal Remaining);

public record MonthlyReportDto(
    DateOnly Month,
    string CentreName,
    decimal Expected,
    decimal Collected,
    decimal Outstanding,
    double CollectionRate,
    int StudentsCount,
    int ActiveGroups,
    int NewStudents,
    AttendanceReportDto Attendance,
    IReadOnlyList<GroupReportDto> ByGroup,
    IReadOnlyList<AbsenteeDto> TopAbsentees,
    IReadOnlyList<MethodTotalDto> ByMethod);

public record AttendanceReportDto(int Sessions, int Records, int Present, int Absent, int Late, int Excused, double Rate);

public record GroupReportDto(
    int GroupId,
    string Name,
    string Teacher,
    int Students,
    decimal Expected,
    decimal Collected,
    decimal Outstanding,
    double AttendanceRate);

public record AbsenteeDto(int StudentId, string Student, string Group, int Absences, string GuardianPhone);

public record MethodTotalDto(string Method, decimal Total);
