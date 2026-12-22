using System.Globalization;
using Monei.Core;
using NUnit.Framework;

namespace Monei.Core.Tests;

[TestFixture]
public class DateRangeTests
{
    [Test]
    public void IsValid_AcceptsSameDayAndReversedTimes()
    {
        Assert.That(DateRange.IsValid(new DateTime(2025, 6, 1, 23, 0, 0), new DateTime(2025, 6, 1, 1, 0, 0)), Is.True);
        Assert.That(DateRange.IsValid(new DateTime(2025, 6, 1), new DateTime(2025, 6, 30)), Is.True);
    }

    [Test]
    public void IsValid_RejectsStartAfterEnd()
    {
        Assert.That(DateRange.IsValid(new DateTime(2025, 7, 1), new DateTime(2025, 6, 30)), Is.False);
    }

    [Test]
    public void NormalizeForSqlQuery_StripsTimesAndIncludesWholeEndDay()
    {
        var range = DateRange.NormalizeForSqlQuery(new DateTime(2025, 6, 1, 15, 30, 0), new DateTime(2025, 6, 30, 9, 0, 0));

        Assert.That(range.Start, Is.EqualTo(new DateTime(2025, 6, 1)));
        Assert.That(range.End, Is.EqualTo(new DateTime(2025, 7, 1).AddTicks(-1)));
    }

    [TestCase(PredefinedRange.CurrentMonth, "2025-06-01", "2025-06-15")]
    [TestCase(PredefinedRange.CurrentYear, "2025-01-01", "2025-06-15")]
    [TestCase(PredefinedRange.PreviousYear, "2024-01-01", "2024-12-31")]
    [TestCase(PredefinedRange.LastYear, "2024-06-15", "2025-06-15")]
    [TestCase(PredefinedRange.Last5Years, "2020-06-15", "2025-06-15")]
    public void For_BuildsTheExpectedRange(PredefinedRange range, string start, string end)
    {
        var today = new DateTime(2025, 6, 15);

        var result = DateRange.For(range, today);

        Assert.That(result.Start, Is.EqualTo(Parse(start)));
        Assert.That(result.End, Is.EqualTo(Parse(end)));
    }

    [Test]
    public void For_LastYear_FromLeapDayStartsOnFeb28OfPreviousYear()
    {
        var result = DateRange.For(PredefinedRange.LastYear, new DateTime(2024, 2, 29));

        Assert.That(result.Start, Is.EqualTo(new DateTime(2023, 2, 28)));
        Assert.That(result.End, Is.EqualTo(new DateTime(2024, 2, 29)));
    }

    [Test]
    public void For_EveryRangeIsValidForTheQuery()
    {
        foreach (var range in Enum.GetValues<PredefinedRange>())
        {
            var result = DateRange.For(range, new DateTime(2025, 6, 15));

            Assert.That(DateRange.IsValid(result.Start, result.End), Is.True, $"{range} is not a valid range");
        }
    }

    private static DateTime Parse(string date) => DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
