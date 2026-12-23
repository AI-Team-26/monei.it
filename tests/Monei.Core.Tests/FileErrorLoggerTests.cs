using Monei.Core.Diagnostics;
using NUnit.Framework;

namespace Monei.Core.Tests;

[TestFixture]
public class FileErrorLoggerTests
{
    private string logDirectory = string.Empty;

    [SetUp]
    public void SetUp() => logDirectory = Path.Combine(Path.GetTempPath(), $"monei-log-test-{Guid.NewGuid():N}");

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(logDirectory))
        {
            Directory.Delete(logDirectory, recursive: true);
        }
    }

    [Test]
    public void LogError_WritesOperationAndFullExceptionIncludingInner()
    {
        var logger = new FileErrorLogger(logDirectory, () => new DateTime(2026, 12, 23, 10, 0, 0));
        var exception = new InvalidOperationException("outer", new Exception("inner detail"));

        var path = logger.LogError("Load entries", exception);

        var text = File.ReadAllText(path);
        Assert.That(text, Does.Contain("Load entries"));
        Assert.That(text, Does.Contain("outer"));
        Assert.That(text, Does.Contain("inner detail"));
        Assert.That(text, Does.Contain("InvalidOperationException"));
    }

    [Test]
    public void LogStartup_WritesVersionRuntimeAndOperatingSystem()
    {
        var logger = new FileErrorLogger(logDirectory, () => new DateTime(2026, 12, 23, 10, 0, 0));

        logger.LogStartup("1.2.3");

        var text = File.ReadAllText(logger.CurrentLogFilePath);
        Assert.That(text, Does.Contain("1.2.3"));
        Assert.That(text, Does.Contain(".NET"));
        Assert.That(text, Does.Contain("Operating system"));
    }

    [Test]
    public void LogError_AppendsWithoutErasingPreviousSession()
    {
        var logger = new FileErrorLogger(logDirectory, () => new DateTime(2026, 12, 23, 10, 0, 0));
        logger.LogError("Load entries", new Exception("first"));
        logger.LogError("Save entry", new Exception("second"));

        var text = File.ReadAllText(logger.CurrentLogFilePath);
        Assert.That(text, Does.Contain("first"));
        Assert.That(text, Does.Contain("second"));
    }

    [Test]
    public void LogError_RollsToNewFileWhenCurrentFileWouldExceedLimit()
    {
        var logger = new FileErrorLogger(logDirectory, () => new DateTime(2026, 12, 23, 10, 0, 0), maxFileBytes: 100, maxFiles: 3);

        for (var i = 0; i < 10; i++)
        {
            logger.LogError("Load entries", new Exception($"error {i}"));
        }

        var files = Directory.GetFiles(logDirectory, "*.log");
        Assert.That(files.Length, Is.LessThanOrEqualTo(3));
        foreach (var file in files)
        {
            Assert.That(new FileInfo(file).Length, Is.LessThanOrEqualTo(100 + 200), file);
        }
    }

    [Test]
    public void LogError_KeepsOnlyTheNewestThreeFiles()
    {
        Directory.CreateDirectory(logDirectory);
        for (var day = 20; day <= 24; day++)
        {
            File.WriteAllText(Path.Combine(logDirectory, $"monei-202612{day}.log"), "old");
        }
        var logger = new FileErrorLogger(logDirectory, () => new DateTime(2026, 12, 25, 10, 0, 0));

        logger.LogError("Load entries", new Exception("newest"));

        Assert.That(Directory.GetFiles(logDirectory, "*.log").Length, Is.EqualTo(3));
        Assert.That(File.Exists(Path.Combine(logDirectory, "monei-20261225.log")), Is.True);
    }
}
