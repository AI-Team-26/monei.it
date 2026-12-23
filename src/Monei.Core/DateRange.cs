namespace Monei.Core;

// Quick date-range choices shown as buttons in the main window.
public enum PredefinedRange
{
    CurrentMonth,
    CurrentYear,
    PreviousYear,
    LastYear,
    Last5Years
}

// A date range picked in the UI, converted into inclusive bounds for a SQL query.
public readonly record struct DateRange(DateTime Start, DateTime End)
{
    public static bool IsValid(DateTime start, DateTime end) => start.Date <= end.Date;

    public static DateRange NormalizeForSqlQuery(DateTime start, DateTime end)
        => new(start.Date, end.Date.AddDays(1).AddTicks(-1));

    // Ranges that end "today" stop on the given day, like the default current-month view.
    // PreviousYear is the whole calendar year before this one; LastYear is the last twelve months up to today.
    public static DateRange For(PredefinedRange range, DateTime today) => range switch
    {
        PredefinedRange.CurrentMonth => new DateRange(new DateTime(today.Year, today.Month, 1), today),
        PredefinedRange.CurrentYear => new DateRange(new DateTime(today.Year, 1, 1), today),
        PredefinedRange.PreviousYear => new DateRange(new DateTime(today.Year - 1, 1, 1), new DateTime(today.Year - 1, 12, 31)),
        PredefinedRange.LastYear => new DateRange(today.AddYears(-1), today),
        PredefinedRange.Last5Years => new DateRange(today.AddYears(-5), today),
        _ => throw new ArgumentOutOfRangeException(nameof(range))
    };
}
