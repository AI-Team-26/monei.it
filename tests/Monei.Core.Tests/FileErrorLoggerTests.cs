using System.Runtime.InteropServices;
using Monei.Core.Diagnostics;
using NUnit.Framework;

namespace Monei.Core.Tests;

public class FileErrorLoggerTests
{
    private string tempDir = null!;
    private FileErrorLogger logger = null!;

    [SetUp]
    public void Setup()
    {
        tempDir = Path.Combine(Path.GetTempPath(), $"monei-log-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        logger = new FileErrorLogger(tempDir);
    }

    [TearDown]
    public void Cleanup() => Directory.Delete(tempDir, recursive: true);

    [Test]
    public void LogFailure_Records_Operation_And_Full_Exception_Text()
    {
        var error = ThrowNested();

        var logPath = logger.LogFailure("Load entries", error);

        var text = File.ReadAllText(logPath);
        Assert.That(text, Does.Contain("Load entries FAILED"));
        Assert.That(text, Does.Contain("outer boom"));
        Assert.That(text, Does.Contain("inner boom"), "the inner exception must travel with ex.ToString()");
        Assert.That(text, Does.Contain("   at "), "the stack trace must be recorded too");
    }

    [Test]
    public void LogStartup_Records_Version_Runtime_And_Operating_System()
    {
        logger.LogStartup();

        var text = File.ReadAllText(logger.CurrentFilePath);
        Assert.That(text, Does.Contain("STARTUP"));
        Assert.That(text, Does.Contain("version="));
        Assert.That(text, Does.Contain(RuntimeInformation.FrameworkDescription));
        Assert.That(text, Does.Contain(RuntimeInformation.OSDescription));
    }

    [Test]
    public void RollsOver_To_New_File_When_Size_Limit_Is_Reached()
    {
        var smallLogger = new FileErrorLogger(tempDir, maxFileBytes: 400);

        var lastPath = "";
        for (var i = 0; i < 60; i++)
        {
            lastPath = smallLogger.LogFailure("Test op", new Exception(new string('x', 150)));
        }

        var files = Directory.GetFiles(tempDir, "monei-*.log*");
        Assert.That(files.Length, Is.GreaterThan(1), "more than one file means the size limit triggered a rollover");
        foreach (var file in files)
        {
            Assert.That(new FileInfo(file).Length, Is.LessThanOrEqualTo(400), $"{file} stays within the limit");
        }

        Assert.That(File.ReadAllText(lastPath), Does.Contain("Test op FAILED"), "the returned path receives the entry after every rollover");
    }

    [Test]
    public void Rollover_Names_Stay_Sequential_From_The_Day_Stem()
    {
        // Every entry is larger than the limit, so each write moves to the next free name.
        var tinyLogger = new FileErrorLogger(tempDir, maxFileBytes: 10, keepFiles: 10);

        var returned = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            returned.Add(tinyLogger.LogFailure("Test op", new Exception(new string('x', 150))));
        }

        var day = DateTime.Today.ToString("yyyy-MM-dd");
        var expected = new[] { $"monei-{day}.log", $"monei-{day}_02.log", $"monei-{day}_03.log", $"monei-{day}_04.log" };
        // GetFiles returns names in filesystem order; compare them sorted.
        var actual = Directory.GetFiles(tempDir).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal);
        Assert.That(actual, Is.EqualTo(expected));
        Assert.That(returned.Select(p => Path.GetFileName(p)), Is.EqualTo(expected), "each write reports the file that received it");
    }

    [Test]
    public void Keeps_Only_The_Newest_Files()
    {
        // Four logs from earlier sessions, oldest first.
        var sessionStart = DateTime.UtcNow.AddDays(-5);
        for (var day = 1; day <= 4; day++)
        {
            var path = Path.Combine(tempDir, $"monei-2020-01-{day:00}.log");
            File.WriteAllText(path, "old entry" + Environment.NewLine);
            File.SetLastWriteTimeUtc(path, sessionStart.AddHours(day));
        }

        logger.LogFailure("Save entry", new Exception("boom"));

        var remaining = Directory.GetFiles(tempDir, "monei-*").Select(Path.GetFileName).ToArray();
        Assert.That(remaining.Length, Is.EqualTo(3));
        Assert.That(remaining, Does.Contain($"monei-{DateTime.Today:yyyy-MM-dd}.log"));
        Assert.That(remaining, Does.Contain("monei-2020-01-04.log"));
        Assert.That(remaining, Does.Not.Contain("monei-2020-01-01.log"), "the oldest log is dropped");
    }

    [Test]
    public void Logging_Never_Throws_When_Directory_Cannot_Be_Created()
    {
        var blocker = Path.Combine(tempDir, "blocker.txt");
        File.WriteAllText(blocker, "this file blocks the directory");

        var brokenLogger = new FileErrorLogger(blocker);

        Assert.DoesNotThrow(() =>
        {
            brokenLogger.LogStartup();
            brokenLogger.LogFailure("Save entry", new Exception("boom"));
        });
    }

    private static Exception ThrowNested()
    {
        try
        {
            throw new InvalidOperationException("inner boom");
        }
        catch (InvalidOperationException inner)
        {
            return new Exception("outer boom", inner);
        }
    }
}
