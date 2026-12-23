using System.Runtime.InteropServices;

namespace Monei.Core.Diagnostics;

// Writes errors to rolling daily log files under a log folder.
// One file per day, at most MaxFileBytes per file, keeping only the newest MaxFiles files.
// Callers pass only an operation name and an exception, so private entry values never reach the log.
public sealed class FileErrorLogger
{
    public const int DefaultMaxFileBytes = 1024 * 1024;
    public const int DefaultMaxFiles = 3;

    private readonly string logDirectory;
    private readonly Func<DateTime> clock;
    private readonly int maxFileBytes;
    private readonly int maxFiles;
    private readonly object syncRoot = new();

    public FileErrorLogger(string logDirectory, Func<DateTime>? clock = null, int maxFileBytes = DefaultMaxFileBytes, int maxFiles = DefaultMaxFiles)
    {
        this.logDirectory = logDirectory;
        this.clock = clock ?? (() => DateTime.Now);
        this.maxFileBytes = Math.Max(1, maxFileBytes);
        this.maxFiles = Math.Max(1, maxFiles);
    }

    public static FileErrorLogger CreateDefault() =>
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Monei", "logs"));

    public string LogDirectory => logDirectory;

    // The file the next write goes to, based on the current day.
    public string CurrentLogFilePath
    {
        get
        {
            lock (syncRoot)
            {
                return NextFilePath(clock(), 1);
            }
        }
    }

    public void LogStartup(string appVersion)
    {
        Write("Startup", $"App version: {appVersion}\n.NET runtime: {RuntimeInformation.FrameworkDescription}\nOperating system: {RuntimeInformation.OSDescription}");
    }

    public string LogError(string operation, Exception exception)
    {
        var path = Write(operation, exception.ToString());
        return path;
    }

    private string Write(string operation, string details)
    {
        var now = clock();
        var entry = $"[{now:yyyy-MM-dd HH:mm:ss}] {operation}\n{details}\n\n";
        lock (syncRoot)
        {
            Directory.CreateDirectory(logDirectory);
            var path = NextFilePath(now, entry.Length);
            try
            {
                File.AppendAllText(path, entry);
                PruneOldFiles();
            }
            catch (IOException)
            {
                // A failed log write must not hide the original error.
            }
            return path;
        }
    }

    // First file for today that still has room for this entry; rolls to a numbered file when full.
    private string NextFilePath(DateTime now, int entryBytes = 0)
    {
        var baseName = $"monei-{now:yyyyMMdd}";
        var candidate = Path.Combine(logDirectory, $"{baseName}.log");
        if (!File.Exists(candidate) || entryBytes == 0)
        {
            return candidate;
        }

        var suffix = 2;
        while (File.Exists(candidate) && new FileInfo(candidate).Length + entryBytes > maxFileBytes)
        {
            candidate = Path.Combine(logDirectory, $"{baseName}-{suffix}.log");
            suffix++;
        }

        return candidate;
    }

    private void PruneOldFiles()
    {
        var files = Directory.GetFiles(logDirectory, "*.log")
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.Name, StringComparer.Ordinal)
            .ToList();

        foreach (var oldFile in files.Skip(maxFiles))
        {
            oldFile.Delete();
        }
    }
}
