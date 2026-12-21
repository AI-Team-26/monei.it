using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Monei.Core;
using Monei.Core.Entities;
using Monei.Core.Repositories;

namespace Monei.Desktop;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IRegistryEntryRepository registryEntries;
    private readonly IRepository<Category, int> categories;

    [ObservableProperty]
    private DateTime _startDate = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    [ObservableProperty]
    private DateTime _endDate = DateTime.Today;

    [ObservableProperty]
    private ObservableCollection<RegistryEntryListItem> _entries = [];

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusText = "Ready";

    public MainWindowViewModel(IRegistryEntryRepository registryEntries, IRepository<Category, int> categories)
    {
        this.registryEntries = registryEntries;
        this.categories = categories;

        // First screen: show the current month without waiting for a click.
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (IsLoading)
        {
            return;
        }

        if (StartDate.Date > EndDate.Date)
        {
            StatusText = "Start date must be on or before end date.";
            return;
        }

        IsLoading = true;
        try
        {
            // The Date column is a plain date, so include the whole end day.
            var start = StartDate.Date;
            var end = EndDate.Date.AddDays(1).AddTicks(-1);
            var loadedEntries = await registryEntries.GetByDateRangeAsync(start, end);
            var loadedCategories = await categories.GetAllAsync();

            Entries = new ObservableCollection<RegistryEntryListItem>(
                RegistryEntryListItem.CreateList(loadedEntries, loadedCategories));
            StatusText = $"{Entries.Count} entries from {start:yyyy-MM-dd} to {EndDate:yyyy-MM-dd}.";
        }
        catch (Exception ex)
        {
            StatusText = $"Failed to load entries: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
