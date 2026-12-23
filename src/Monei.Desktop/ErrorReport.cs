namespace Monei.Desktop;

// A logged failure ready to show in the error dialog: what failed, the full text, and where it was logged.
public sealed record ErrorReport(string Operation, string Details, string LogFilePath);
