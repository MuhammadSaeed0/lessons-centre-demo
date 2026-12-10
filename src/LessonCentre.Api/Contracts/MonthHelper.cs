namespace LessonCentre.Api.Contracts;

public static class MonthHelper
{
    /// <summary>
    /// بيقرأ الشهر من "2026-12" أو "2026-12-01" ويرجع أول يوم في الشهر.
    /// </summary>
    public static DateOnly Parse(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            var parts = value.Split('-', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 &&
                int.TryParse(parts[0], out var year) &&
                int.TryParse(parts[1], out var month) &&
                month >= 1 && month <= 12 && year >= 2000 && year <= 2100)
            {
                return new DateOnly(year, month, 1);
            }
        }

        var today = DateTime.Today;
        return new DateOnly(today.Year, today.Month, 1);
    }

    public static string Format(DateOnly month) => $"{month.Year:D4}-{month.Month:D2}";
}
