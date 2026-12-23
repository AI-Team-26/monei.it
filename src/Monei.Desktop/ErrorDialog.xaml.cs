using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace Monei.Desktop;

// Shows the full error text for a failed Load or Save, with a copy action and the log file path.
public partial class ErrorDialog : Window
{
    private readonly string logFilePath;

    public ErrorDialog(string operation, string details, string logFilePath)
    {
        InitializeComponent();
        OperationText.Text = operation;
        DetailsText.Text = details;
        this.logFilePath = logFilePath;
        LogPathText.Text = logFilePath;
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(DetailsText.Text);
    }

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        var folder = Path.GetDirectoryName(logFilePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
