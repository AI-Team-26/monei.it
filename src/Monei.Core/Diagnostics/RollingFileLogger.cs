using System.Reflection;
using System.Runtime.InteropServices;

namespace Monei.Core.Diagnostics;

/// <summary>
/// Writes error diagnostics to rolling log files under %LocalAppData%\Monei\logs.
/// One file per day by default, rotated when a size limit is reached, and pruned
/// so at most a fixed number of files are kept. Log entries never contain private
/// entry values (amounts, notes); callers pass only operation names and exceptions.
/// </summary>
public sealed class RollingFileLogger
{
    private readonly object _gate = new();
    private readonly string _logsDirectory;
    private readonly int _maxFileSizeBytes;
    private readonly int _maxFiles;

    public RollingFileLogger(string? logsDirectory = null, int maxFileSizeBytes = 1_048_576, int maxFiles = 3)
    {
        _logsDirectory = logsDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Monei", "logs");
        _maxFileSizeBytes = maxFileSizeBytes;
        _maxFiles = maxFiles;
    }

    /// <summary>Path of the newest log file written so far.</summary>
    public string CurrentLogFilePath { get; private set; } = string.Empty;

    /// <summary>Records application version, .NET runtime and operating system at startup.</summary>
    public void LogStartup()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";
        WriteBlock($"startup app={version} runtime={RuntimeInformation.FrameworkDescription} os={Environment.OSVersion.VersionString}");
    }

    /// <summary>Records a failed operation with its full exception text (stack trace and inner exceptions).</summary>
    public void LogError(string operation, Exception exception) =>
        WriteBlock($"{operation} failed:\n{exception.ToString()}");

    private void WriteBlock(string block)
    {
        lock (_gate)
        {
            Directory.CreateDirectory(_logsDirectory);
            var path = NextLogFile(block.Length);
            File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {block}\r\n\r\n");
            CurrentLogFilePath = path;
            PruneOldFiles();
        }
    }

    // Reuse today's file while it fits; otherwise start a timestamped rotation file.
    private string NextLogFile(int incomingLength)
    {
        var date = DateTime.Now.ToString("yyyy-MM-dd");
        var dailyPath = Path.Combine(_logsDirectory, $"monei-{date}.log");

        if (!File.Exists(dailyPath) || new FileInfo(dailyPath).Length + incomingLength <= _maxFileSizeBytes)
        {
            return dailyPath;
        }

        var rotatedPath = Path.Combine(_logsDirectory, $"monei-{date}-{DateTime.Now:HHmmssfff}.log");
        while (File.Exists(rotatedPath))
        {
            rotatedPath = Path.Combine(_logsDirectory, $"monei-{date}-{Guid.NewGuid():N}.log");
        }

        return rotatedPath;
    }

    // Keep only the most recently written files within the retention limit.
    private void PruneOldFiles()
    {
        var files = Directory.GetFiles(_logsDirectory, "*.log")
            .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
            .ToList();

        foreach (var old in files.Skip(_maxFiles))
        {
            if (old != CurrentLogFilePath)
            {
                File.Delete(old);
            }
        }
    }
}
