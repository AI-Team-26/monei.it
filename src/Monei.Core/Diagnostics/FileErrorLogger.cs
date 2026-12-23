using System.Reflection;
using System.Runtime.InteropServices;

namespace Monei.Core.Diagnostics;

// Rolling file logger used by the desktop app. One file per day under %LocalAppData%\Monei\logs,
// rolled over when a file grows past the size limit, and only the newest files are kept.
public sealed class FileErrorLogger : IErrorLogger
{
    private const long DefaultMaxFileBytes = 1_000_000;
    private const int DefaultKeepFiles = 3;

    private readonly string directory;
    private readonly long maxFileBytes;
    private readonly int keepFiles;
    private readonly object sync = new();

    public FileErrorLogger(string? directory = null, long maxFileBytes = DefaultMaxFileBytes, int keepFiles = DefaultKeepFiles)
    {
        this.directory = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Monei", "logs");
        this.maxFileBytes = maxFileBytes;
        this.keepFiles = keepFiles;
        CurrentFilePath = Path.Combine(this.directory, $"monei-{DateTime.Today:yyyy-MM-dd}.log");
    }

    // Updated on every write, so it stays correct after a size-based rollover.
    public string CurrentFilePath { get; private set; }

    public void LogStartup()
    {
        var version = (Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly()).GetName()?.Version?.ToString() ?? "unknown";
        Append($"STARTUP version={version} runtime={RuntimeInformation.FrameworkDescription} os={RuntimeInformation.OSDescription}");
    }

    public string LogFailure(string operation, Exception error)
    {
        Append($"{operation} FAILED{Environment.NewLine}{error}");
        return CurrentFilePath;
    }

    private void Append(string message)
    {
        try
        {
            lock (sync)
            {
                Directory.CreateDirectory(directory);

                var line = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z] {message}{Environment.NewLine}";
                var stem = $"monei-{DateTime.Today:yyyy-MM-dd}";
                var current = CurrentFilePath ?? "";
                var sameDay = Path.GetFileName(current).StartsWith(stem);
                var path = sameDay ? current : Path.Combine(directory, $"{stem}.log");
                if (File.Exists(path) && new FileInfo(path).Length + line.Length > maxFileBytes)
                {
                    // Today's file is full: continue in _02.log, _03.log, ...
                    path = NextRolloverPath(stem);
                }

                File.AppendAllText(path, line);
                CurrentFilePath = path;
                PruneOldFiles();
            }
        }
        catch
        {
            // Diagnostics must never break the app they report on.
        }
    }

    // When today's file is full, continue in monei-YYYY-MM-DD_02.log, _03.log, ...
    private string NextRolloverPath(string stem)
    {
        for (var index = 2; ; index++)
        {
            var candidate = Path.Combine(directory, $"{stem}_{index:00}.log");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }
    }

    private void PruneOldFiles()
    {
        foreach (var stale in Directory.GetFiles(directory, "monei-*.log*")
                     .OrderByDescending(File.GetLastWriteTimeUtc)
                     .ThenByDescending(file => file, StringComparer.Ordinal)
                     .Skip(keepFiles))
        {
            try
            {
                File.Delete(stale);
            }
            catch
            {
                // A locked or missing old log is not worth failing over.
            }
        }
    }
}
