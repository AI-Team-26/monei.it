using System.Windows;
using CommunityToolkit.Mvvm.DependencyInjection;
using Monei.Core.Diagnostics;

namespace Monei.Desktop;

public partial class MainWindow : Window
{
    private readonly RollingFileLogger _logger;

    public MainWindow(MainWindowViewModel viewModel, RollingFileLogger logger)
    {
        InitializeComponent();
        DataContext = viewModel;
        _logger = logger;
        viewModel.ErrorOccurred += ShowErrorDialog;
    }

    private void ShowErrorDialog(string exceptionText)
    {
        new ErrorDialog(exceptionText, _logger.CurrentLogFilePath) { Owner = this }.ShowDialog();
    }
}