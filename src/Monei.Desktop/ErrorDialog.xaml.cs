using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Monei.Core.Diagnostics;

namespace Monei.Desktop;

public partial class ErrorDialog : Window
{
    private readonly ErrorDialogViewModel _viewModel;

    public ErrorDialog(string errorMessage, string exceptionText, AppLogger logger)
    {
        InitializeComponent();

        _viewModel = new ErrorDialogViewModel(errorMessage, exceptionText, logger);
        DataContext = _viewModel;
    }
}

internal sealed class ErrorDialogViewModel : ObservableObject
{
    public string ErrorMessage { get; }
    public string ExceptionText { get; }
    public string LogFilePath { get; }

    public ICommand CopyCommand { get; }
    public ICommand OpenFolderCommand { get; }

    public ErrorDialogViewModel(string errorMessage, string exceptionText, AppLogger logger)
    {
        ErrorMessage = errorMessage;
        ExceptionText = exceptionText;
        LogFilePath = logger.GetCurrentLogFilePath();

        CopyCommand = new RelayCommand(CopyToClipboard);
        OpenFolderCommand = new RelayCommand(OpenLogFileFolder);
    }

    private void CopyToClipboard()
    {
        try
        {
            Clipboard.SetText(ExceptionText);
        }
        catch
        {
            // Ignore clipboard failures.
        }
    }

    private void OpenLogFileFolder()
    {
        var directory = Path.GetDirectoryName(LogFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Process.Start(new ProcessStartInfo(directory) { UseShellExecute = true });
        }
    }
}
