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
    private readonly IRepository<Subcategory, int> subcategories;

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

    public MainWindowViewModel(
        IRegistryEntryRepository registryEntries,
        IRepository<Category, int> categories,
        IRepository<Subcategory, int> subcategories)
    {
        this.registryEntries = registryEntries;
        this.categories = categories;
        this.subcategories = subcategories;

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

        if (!DateRange.IsValid(StartDate, EndDate))
        {
            StatusText = "Start date must be on or before end date.";
            return;
        }

        IsLoading = true;
        try
        {
            var range = DateRange.NormalizeForSqlQuery(StartDate, EndDate);
            var loadedEntries = await registryEntries.GetByDateRangeAsync(range.Start, range.End);
            var loadedCategories = await categories.GetAllAsync();
            var loadedSubcategories = await subcategories.GetAllAsync();

            Entries = new ObservableCollection<RegistryEntryListItem>(
                RegistryEntryListItem.CreateList(loadedEntries, loadedCategories, loadedSubcategories));
            StatusText = $"{Entries.Count} entries from {range.Start:yyyy-MM-dd} to {EndDate:yyyy-MM-dd}.";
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

    [RelayCommand]
    private Task ApplyPredefinedRangeAsync(PredefinedRange range)
    {
        var predefined = DateRange.For(range, DateTime.Today);
        StartDate = predefined.Start;
        EndDate = predefined.End;
        return LoadAsync();
    }
}
