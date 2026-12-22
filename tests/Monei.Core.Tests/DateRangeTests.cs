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
}
