namespace Monei.Core.Diagnostics;

// Writes application diagnostics to rolling text files on disk.
public interface IErrorLogger
{
    // Records app version, .NET runtime and operating system once per session.
    void LogStartup();

    // Records the operation that failed together with the full exception text.
    // Returns the full path of the log file that received the entry.
    // Callers must pass no private data (amounts, notes) beyond what the exception carries.
    string LogFailure(string operation, Exception error);
}
