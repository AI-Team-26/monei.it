namespace Monei.Core;

// A date range picked in the UI, converted into inclusive bounds for a SQL query.
public readonly record struct DateRange(DateTime Start, DateTime End)
{
    public static bool IsValid(DateTime start, DateTime end) => start.Date <= end.Date;

    public static DateRange NormalizeForSqlQuery(DateTime start, DateTime end)
        => new(start.Date, end.Date.AddDays(1).AddTicks(-1));
}
