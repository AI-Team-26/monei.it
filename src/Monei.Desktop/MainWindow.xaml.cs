using System.Windows;
using CommunityToolkit.Mvvm.DependencyInjection;

namespace Monei.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.OperationFailed += (_, failure) => ShowErrorDialog(failure);
    }

    private void ShowErrorDialog(OperationFailure failure)
    {
        var dialog = new ErrorDialog(failure) { Owner = this };
        dialog.ShowDialog();
    }
}
