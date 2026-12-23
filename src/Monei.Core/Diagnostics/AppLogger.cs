// Logs application errors to rolling daily files under %LocalAppData%\Monei\logs.
// Records startup info once, then appends error entries with full exception details.
using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace Monei.Core.Diagnostics;

public sealed class AppLogger : IDisposable
{
    private const string LogFolderName = "Monei";
    private const string LogFileNamePrefix = "monei-";
    private const int MaxFileSizeBytes = 1_048_576; // 1 MB
    private const int MaxFileCount = 3;

    private readonly string _logFolderPath;
    private bool _disposed;
    private bool _startupLogged;

    public AppLogger()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _logFolderPath = Path.Combine(localAppData, LogFolderName);
        Directory.CreateDirectory(_logFolderPath);
    }

    // For unit tests: treats the argument as the exact log folder path.
    internal AppLogger(string logFolderPath)
    {
        _logFolderPath = logFolderPath;
        Directory.CreateDirectory(_logFolderPath);
    }

    public void WriteStartupInfo()
    {
        if (_startupLogged)
        {
            return;
        }

        var version = Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "unknown";
        var runtime = Environment.Version.ToString();
        var os = Environment.OSVersion.ToString();

        AppendLine("=== Application started ===");
        AppendLine($"Version: {version}");
        AppendLine($".NET Runtime: {runtime}");
        AppendLine($"OS: {os}");
        AppendLine("");

        _startupLogged = true;
    }

    public void WriteError(string operation, Exception ex)
    {
        WriteStartupInfo();

        var sb = new StringBuilder();
        sb.AppendLine($"[{DateTime.UtcNow:O}] ERROR - {operation}");
        sb.Append(ex.ToString());
        sb.AppendLine();

        AppendLine(sb.ToString());
    }

    public string GetCurrentLogFilePath()
    {
        var fileName = $"{LogFileNamePrefix}{DateTime.Today:yyyy-MM-dd}.log";
        return Path.Combine(_logFolderPath, fileName);
    }

    private void AppendLine(string text)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            var targetPath = GetCurrentLogFilePath();
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

            if (File.Exists(targetPath))
            {
                var fileInfo = new FileInfo(targetPath);
                if (fileInfo.Length >= MaxFileSizeBytes)
                {
                    RotateLogsIfNeeded();
                }
            }

            File.AppendAllText(targetPath, text + Environment.NewLine);
        }
        catch
        {
            // If logging fails silently — nothing to do.
        }
    }

    private void RotateLogsIfNeeded()
    {
        var files = GetLogFilesNewestFirst();
        while (files.Count > MaxFileCount)
        {
            var oldest = files[^1];
            try
            {
                File.Delete(oldest.FullName);
            }
            catch
            {
                // Ignore delete failures.
            }

            files.RemoveAt(files.Count - 1);
        }
    }

    private List<FileInfo> GetLogFilesNewestFirst()
    {
        var result = new List<FileInfo>();
        foreach (var file in Directory.GetFiles(_logFolderPath, $"{LogFileNamePrefix}*.log"))
        {
            result.Add(new FileInfo(file));
        }

        result.Sort((a, b) => b.LastWriteTime.CompareTo(a.LastWriteTime));
        return result;
    }

    public void Dispose()
    {
        _disposed = true;
    }
}
