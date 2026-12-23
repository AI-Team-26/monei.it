using System.Diagnostics;
using System.Windows;

namespace Monei.Desktop;

public partial class ErrorDialog : Window
{
    private readonly OperationFailure failure;

    public ErrorDialog(OperationFailure failure)
    {
        this.failure = failure;
        InitializeComponent();

        Title = $"{failure.Operation} failed";
        SummaryText.Text = $"{failure.Operation} did not complete. Full details are below.";
        DetailBox.Text = failure.Error.ToString();
        LogPathText.Text = $"Log file: {failure.LogFilePath}";
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(DetailBox.Text);
        }
        catch
        {
            // Another process holds the clipboard; skipping the copy is better than crashing.
        }
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{failure.LogFilePath}\""));
        }
        catch
        {
            // Explorer is unavailable; nothing else to do.
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
