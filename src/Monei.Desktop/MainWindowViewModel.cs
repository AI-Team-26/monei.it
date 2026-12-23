using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Monei.Core;
using Monei.Core.Diagnostics;
using Monei.Core.Entities;
using Monei.Core.Repositories;

namespace Monei.Desktop;

// What the UI needs when an operation fails: which one, why, and where the full text was logged.
public sealed record OperationFailure(string Operation, Exception Error, string LogFilePath);

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IRegistryEntryRepository registryEntries;
    private readonly IRepository<Category, int> categories;
    private readonly IRepository<Subcategory, int> subcategories;
    private readonly IErrorLogger errorLogger;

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

    // Raised so the main window can show a modal dialog with the full exception.
    public event EventHandler<OperationFailure>? OperationFailed;

    public MainWindowViewModel(
        IRegistryEntryRepository registryEntries,
        IRepository<Category, int> categories,
        IRepository<Subcategory, int> subcategories,
        IErrorLogger errorLogger)
    {
        this.registryEntries = registryEntries;
        this.categories = categories;
        this.subcategories = subcategories;
        this.errorLogger = errorLogger;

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
            ReportFailure("Load entries", ex);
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
            ReportFailure("Save entry", ex);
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

    private void ReportFailure(string operation, Exception ex)
    {
        errorLogger.LogFailure(operation, ex);
        StatusText = $"Failed to {operation.ToLowerInvariant()}.";
        OperationFailed?.Invoke(this, new OperationFailure(operation, ex, errorLogger.CurrentFilePath));
    }
}
