using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Monei.Core;
using Monei.Core.Diagnostics;
using Monei.Core.Entities;
using Monei.Core.Repositories;

namespace Monei.Desktop;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IRegistryEntryRepository registryEntries;
    private readonly IRepository<Category, int> categories;
    private readonly IRepository<Subcategory, int> subcategories;
    private readonly AppLogger logger;

    private IReadOnlyList<Subcategory> allSubcategories = [];

    [ObservableProperty]
    private DateTime startDate = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    [ObservableProperty]
    private DateTime endDate = DateTime.Today;

    [ObservableProperty]
    private ObservableCollection<RegistryEntryListItem> entries = [];

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string statusText = "Ready";

    [ObservableProperty]
    private ObservableCollection<Category> categoryOptions = [];

    [ObservableProperty]
    private ObservableCollection<Subcategory> availableSubcategories = [];

    [ObservableProperty]
    private bool isEditorVisible;

    [ObservableProperty]
    private bool isSaving;

    [ObservableProperty]
    private DateTime entryDate = DateTime.Today;

    [ObservableProperty]
    private string entryAmountText = string.Empty;

    public IReadOnlyList<OperationType> OperationTypes { get; } = Enum.GetValues<OperationType>();

    [ObservableProperty]
    private OperationType entryOperationType = OperationType.Outcome;

    [ObservableProperty]
    private Category? selectedCategory;

    [ObservableProperty]
    private Subcategory? selectedSubcategory;

    [ObservableProperty]
    private string entryNote = string.Empty;

    public MainWindowViewModel(
        IRegistryEntryRepository registryEntries,
        IRepository<Category, int> categories,
        IRepository<Subcategory, int> subcategories,
        AppLogger logger)
    {
        this.registryEntries = registryEntries;
        this.categories = categories;
        this.subcategories = subcategories;
        this.logger = logger;

        // First screen: show the current month without waiting for a click.
        _ = LoadAsync();
    }

    partial void OnSelectedCategoryChanged(Category? value) => RefreshAvailableSubcategories();

    private void RefreshAvailableSubcategories()
    {
        var categoryId = SelectedCategory?.Id;
        AvailableSubcategories = new ObservableCollection<Subcategory>(allSubcategories.Where(s => s.CategoryId == categoryId));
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
            allSubcategories = await subcategories.GetAllAsync();

            CategoryOptions = new ObservableCollection<Category>(loadedCategories);
            RefreshAvailableSubcategories();
            Entries = new ObservableCollection<RegistryEntryListItem>(
                RegistryEntryListItem.CreateList(loadedEntries, loadedCategories, allSubcategories));
            StatusText = $"{Entries.Count} entries from {range.Start:yyyy-MM-dd} to {EndDate:yyyy-MM-dd}.";
        }
        catch (Exception ex)
        {
            logger.WriteError("Load entries", ex);
            ShowErrorDialog("Failed to load entries", ex);
            StatusText = "Failed to load entries. See details.";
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

    [RelayCommand]
    private void NewEntry()
    {
        EntryDate = DateTime.Today;
        EntryAmountText = string.Empty;
        EntryOperationType = OperationType.Outcome;
        SelectedCategory = null;
        SelectedSubcategory = null;
        EntryNote = string.Empty;
        IsEditorVisible = true;
    }

    [RelayCommand]
    private async Task SaveEntryAsync()
    {
        if (IsSaving)
        {
            return;
        }

        if (!decimal.TryParse(EntryAmountText.Trim(), out var amount))
        {
            StatusText = "Enter a valid amount.";
            return;
        }

        if (SelectedCategory is null)
        {
            StatusText = "Pick a category for the entry.";
            return;
        }

        IsSaving = true;
        try
        {
            var entry = new RegistryEntry
            {
                AccountId = 0, // TODO: use the logged-in account once login lands.
                CreationDate = DateTime.Now,
                Date = EntryDate,
                Amount = amount,
                OperationType = (short)EntryOperationType,
                CategoryId = SelectedCategory.Id,
                SubCategoryId = SelectedSubcategory?.Id,
                Note = string.IsNullOrWhiteSpace(EntryNote) ? null : EntryNote.Trim()
            };

            await registryEntries.CreateAsync(entry);
            IsEditorVisible = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            logger.WriteError("Save entry", ex);
            ShowErrorDialog("Failed to save entry", ex);
            StatusText = "Failed to save entry. See details.";
        }
        finally
        {
            IsSaving = false;
        }
    }

    [RelayCommand]
    private void CancelEntry()
    {
        IsEditorVisible = false;
    }

    private void ShowErrorDialog(string message, Exception ex)
    {
        var dialog = new ErrorDialog(message, ex.ToString(), logger);
        dialog.Owner = Application.Current.MainWindow;
        dialog.ShowDialog();
    }
}
