using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Monei.Desktop;

/// <summary>Modal dialog that shows the full exception text of a failed Load or Save operation.</summary>
public partial class ErrorDialog : Window
{
    private readonly string _exceptionText;
    private readonly string _logFilePath;

    public ErrorDialog(string exceptionText, string logFilePath)
    {
        InitializeComponent();
        _exceptionText = exceptionText;
        _logFilePath = logFilePath;
        ExceptionBox.Text = exceptionText;
        LogPathLabel.Text = $"Log file: {logFilePath}";
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_exceptionText);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // Clipboard unavailable (for example on non-Windows hosts); nothing to do.
        }
    }

    private void OnOpenFolderClick(object sender, RoutedEventArgs e)
    {
        var directory = Path.GetDirectoryName(_logFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Process.Start(new ProcessStartInfo(directory) { UseShellExecute = true });
        }
    }

    private void OnOkClick(object sender, RoutedEventArgs e) => Close();
}
