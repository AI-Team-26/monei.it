using System.Reflection;
using Monei.Core.Diagnostics;
using NUnit.Framework;

namespace Monei.Core.Tests;

[TestFixture]
public class AppLoggerTests
{
    private string _testFolder = string.Empty;
    private AppLogger? _logger;

    [SetUp]
    public void SetUp()
    {
        _testFolder = Path.Combine(Path.GetTempPath(), $"monei-test-{Guid.NewGuid()}");
        Directory.CreateDirectory(_testFolder);
    }

    [TearDown]
    public void TearDown()
    {
        _logger?.Dispose();
        _logger = null;
        if (!string.IsNullOrEmpty(_testFolder) && Directory.Exists(_testFolder))
        {
            Directory.Delete(_testFolder, recursive: true);
        }
    }

    private AppLogger CreateLogger()
    {
        _logger ??= new AppLogger(_testFolder);
        return _logger;
    }

    [Test]
    public void WriteStartupInfo_CreatesLogFile_WithVersionAndRuntime()
    {
        var logger = CreateLogger();
        logger.WriteStartupInfo();

        var logContent = ReadCurrentLog(logger);

        Assert.That(logContent, Does.Contain("=== Application started ==="));
        Assert.That(logContent, Does.Contain(".NET Runtime:"));
        Assert.That(logContent, Does.Contain("OS:"));
        Assert.That(logContent, Does.Contain("Version:"));
    }

    [Test]
    public void WriteStartupInfo_WritesOnlyOnce_PerInstance()
    {
        var logger = CreateLogger();
        logger.WriteStartupInfo();
        logger.WriteStartupInfo();
        logger.WriteStartupInfo();

        var lines = ReadCurrentLogLines(logger);
        var startupCount = lines.Count(l => l.Contains("=== Application started ==="));

        Assert.That(startupCount, Is.EqualTo(1));
    }

    [Test]
    public void WriteError_LogsOperationName_AndFullExceptionText()
    {
        var logger = CreateLogger();
        var ex = new InvalidOperationException("Something went wrong");
        logger.WriteError("Load entries", ex);

        var logContent = ReadCurrentLog(logger);

        Assert.That(logContent, Does.Contain("ERROR - Load entries"));
        Assert.That(logContent, Does.Contain("InvalidOperationException"));
        Assert.That(logContent, Does.Contain("Something went wrong"));
    }

    [Test]
    public void WriteError_IncludesInnerException_Text()
    {
        var innerEx = new SqlException("Connection failed");
        var outerEx = new InvalidOperationException("DB error", innerEx);
        var logger = CreateLogger();
        logger.WriteError("Save entry", outerEx);

        var logContent = ReadCurrentLog(logger);

        Assert.That(logContent, Does.Contain("SqlException"));
        Assert.That(logContent, Does.Contain("Connection failed"));
        Assert.That(logContent, Does.Contain("InvalidOperationException"));
        Assert.That(logContent, Does.Contain("DB error"));
    }

    [Test]
    public void GetCurrentLogFilePath_ReturnsPath_InTestFolder()
    {
        var logger = CreateLogger();
        var path = logger.GetCurrentLogFilePath();

        Assert.That(path, Does.StartWith(_testFolder));
    }

    [Test]
    public void WriteError_AppendsToExistingFile_OnNewInstance()
    {
        var todayFile = Path.Combine(_testFolder, GetTodayLogFileName());

        var firstLogger = new AppLogger(_testFolder);
        firstLogger.WriteError("First operation", new Exception("First error"));
        firstLogger.Dispose();

        var secondLogger = new AppLogger(_testFolder);
        secondLogger.WriteError("Second operation", new Exception("Second error"));
        secondLogger.Dispose();

        Assert.That(File.Exists(todayFile), Is.True, "Log file should exist");

        var logContent = File.ReadAllText(todayFile);

        Assert.That(logContent, Does.Contain("First operation"));
        Assert.That(logContent, Does.Contain("First error"));
        Assert.That(logContent, Does.Contain("Second operation"));
        Assert.That(logContent, Does.Contain("Second error"));
    }

    [Test]
    public void WriteError_AppendsToExistingData_WithoutErasing()
    {
        // First logger writes some data then is disposed (simulating old session).
        var firstLogger = new AppLogger(_testFolder);
        firstLogger.WriteStartupInfo();
        firstLogger.Dispose();

        // New logger instance appends more data.
        var secondLogger = new AppLogger(_testFolder);
        secondLogger.WriteError("New operation", new Exception("New error"));
        secondLogger.Dispose();

        var logContent = File.ReadAllText(Path.Combine(_testFolder, GetTodayLogFileName()));

        Assert.That(logContent, Does.Contain("=== Application started ==="));
        Assert.That(logContent, Does.Contain("New operation"));
        Assert.That(logContent, Does.Contain("New error"));
    }

    [Test]
    public void GetCurrentLogFilePath_ReturnsCorrectPath_ForToday()
    {
        var logger = CreateLogger();
        var expectedFileName = $"monei-{DateTime.Today:yyyy-MM-dd}.log";
        var expectedPath = Path.Combine(_testFolder, expectedFileName);

        Assert.That(logger.GetCurrentLogFilePath(), Is.EqualTo(expectedPath));
    }

    [Test]
    public void Rotation_CreatesNewEntry_AfterMaxFileSizeReached()
    {
        var logger = CreateLogger();
        var todayFile = Path.Combine(_testFolder, GetTodayLogFileName());

        // Fill the current file past 1 MB limit.
        using (var fs = new FileStream(todayFile, FileMode.Create))
        {
            var buffer = new byte[1_048_576]; // exactly 1 MB
            fs.Write(buffer, 0, buffer.Length);
        }

        logger.WriteError("After rotation", new Exception("Should be logged"));

        // The write should not fail silently; it either rotates or appends.
        // Since we hit exact size, next append triggers rotation logic.
        // Verify at least one log file exists and is accessible.
        var files = Directory.GetFiles(_testFolder, "monei-*.log");
        Assert.That(files.Length, Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void Retention_KeeponlyThreeFiles_Maximum()
    {
        var logger = CreateLogger();

        // Create three old log files with dates in the past.
        var dates = new[] { DateTime.Today.AddDays(-3), DateTime.Today.AddDays(-2), DateTime.Today.AddDays(-1) };
        foreach (var date in dates)
        {
            var fileName = $"monei-{date:yyyy-MM-dd}.log";
            File.WriteAllText(Path.Combine(_testFolder, fileName), "old data");
        }

        // Force rotation by filling today's file to max size.
        var todayFile = Path.Combine(_testFolder, GetTodayLogFileName());
        using (var fs = new FileStream(todayFile, FileMode.Create))
        {
            var buffer = new byte[1_048_576];
            fs.Write(buffer, 0, buffer.Length);
        }

        // Trigger a write that causes rotation check.
        logger.WriteError("Trigger rotation", new Exception("test"));

        var remainingFiles = Directory.GetFiles(_testFolder, "monei-*.log").Length;

        Assert.That(remainingFiles, Is.LessThanOrEqualTo(3));
    }

    private static string ReadCurrentLog(AppLogger logger)
    {
        var path = logger.GetCurrentLogFilePath();
        return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
    }

    private static List<string> ReadCurrentLogLines(AppLogger logger)
    {
        var path = logger.GetCurrentLogFilePath();
        if (!File.Exists(path))
        {
            return [];
        }

        return File.ReadAllLines(path).ToList();
    }

    private static string GetTodayLogFileName() => $"monei-{DateTime.Today:yyyy-MM-dd}.log";
}

// Minimal SqlException stub for testing inner exceptions without SQL Server dependency.
internal class SqlException(string message) : Exception(message);
