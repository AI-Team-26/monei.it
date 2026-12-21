namespace Monei.Core;

// A date range picked in the UI, as whole days. The Date column is a plain
// date, so the end day must be included in full when querying.
public readonly record struct DateRange(DateTime Start, DateTime End)
{
    public static bool IsValid(DateTime start, DateTime end) => start.Date <= end.Date;

    public static DateRange Normalize(DateTime start, DateTime end)
        => new(start.Date, end.Date.AddDays(1).AddTicks(-1));
}
