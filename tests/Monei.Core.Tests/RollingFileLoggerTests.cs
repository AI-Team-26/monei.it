using Monei.Core.Diagnostics;
using NUnit.Framework;

namespace Monei.Core.Tests;

public class RollingFileLoggerTests
{
    private string _logsDirectory = null!;

    [SetUp]
    public void SetUp()
    {
        _logsDirectory = Path.Combine(Path.GetTempPath(), "monei-logger-tests", Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_logsDirectory))
        {
            Directory.Delete(_logsDirectory, recursive: true);
        }
    }

    [Test]
    public void LogStartup_WritesVersionRuntimeAndOs_ToDailyFile()
    {
        var logger = new RollingFileLogger(_logsDirectory);
        logger.LogStartup();

        var expectedFile = Path.Combine(_logsDirectory, $"monei-{DateTime.Now:yyyy-MM-dd}.log");
        Assert.That(File.Exists(expectedFile), Is.True);

        var content = File.ReadAllText(expectedFile);
        StringAssert.Contains("startup app=", content);
        StringAssert.Contains("runtime=", content);
        StringAssert.Contains("os=", content);
    }

    [Test]
    public void LogError_RecordsOperationAndFullExceptionText_IncludingInnerException()
    {
        var logger = new RollingFileLogger(_logsDirectory);

        Exception failure = null!;
        try
        {
            try
            {
                throw new InvalidOperationException("inner reason");
            }
            catch (InvalidOperationException inner)
            {
                throw new TimeoutException("outer reason", inner);
            }
        }
        catch (TimeoutException ex)
        {
            failure = ex;
        }

        logger.LogError("Save entry", failure);

        var content = ReadAllLogs();
        StringAssert.Contains("Save entry failed:", content);
        StringAssert.Contains("outer reason", content);
        StringAssert.Contains("inner reason", content);
        StringAssert.Contains("at ", content); // stack trace present
    }

    [Test]
    public void RepeatedWrites_AppendInsteadOfErasing_PreviousEntries()
    {
        var logger = new RollingFileLogger(_logsDirectory);
        logger.LogError("Load entries", new Exception("first failure"));
        logger.LogError("Save entry", new Exception("second failure"));

        var content = ReadAllLogs();
        StringAssert.Contains("first failure", content);
        StringAssert.Contains("second failure", content);
    }

    [Test]
    public void WritesBeyondSizeLimit_RotateToNewFile_AndKeepAtMostMaxFiles()
    {
        const int maxFileSizeBytes = 200;
        const int maxFiles = 3;
        var logger = new RollingFileLogger(_logsDirectory, maxFileSizeBytes, maxFiles);

        for (var i = 1; i <= 8; i++)
        {
            logger.LogError($"operation {i}", new Exception(new string('x', 60)));
        }

        var files = Directory.GetFiles(_logsDirectory, "*.log").ToList();
        Assert.That(files.Count, Is.LessThanOrEqualTo(maxFiles));

        // The newest file holds the latest write.
        var newest = files.OrderByDescending(f => File.GetLastWriteTimeUtc(f)).First();
        StringAssert.Contains("operation 8", File.ReadAllText(newest));
    }

    private string ReadAllLogs() =>
        string.Concat(Directory.GetFiles(_logsDirectory, "*.log").Select(File.ReadAllText));
}
