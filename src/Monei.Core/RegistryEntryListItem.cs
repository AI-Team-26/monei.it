using Monei.Core.Entities;

namespace Monei.Core;

// One row shown in the registry list. The database has no foreign keys, so
// the category name is resolved by CategoryId from the loaded categories.
public sealed record RegistryEntryListItem(
    int Id,
    DateTime Date,
    decimal Amount,
    string OperationTypeText,
    string CategoryName,
    string SubCategoryName,
    string Note)
{
    public static IReadOnlyList<RegistryEntryListItem> CreateList(
        IEnumerable<RegistryEntry> entries,
        IEnumerable<Category> categories,
        IEnumerable<Subcategory> subcategories = null!)
    {
        var namesById = categories.ToDictionary(category => category.Id, category => category.Name);
        var subNamesById = (subcategories ?? []).ToDictionary(subcategory => subcategory.Id, subcategory => subcategory.Name);

        return entries
            .OrderByDescending(entry => entry.Date)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new RegistryEntryListItem(
                entry.Id,
                entry.Date,
                entry.Amount,
                DescribeOperationType(entry.OperationType),
                namesById.TryGetValue(entry.CategoryId, out var name) ? name : $"Category {entry.CategoryId}",
                ResolveSubCategoryName(entry.SubCategoryId, subNamesById),
                entry.Note ?? string.Empty))
            .ToList();
    }

    private static string ResolveSubCategoryName(int? subCategoryId, IReadOnlyDictionary<int, string> subNamesById)
        => subCategoryId is null
            ? string.Empty
            : subNamesById.TryGetValue(subCategoryId.Value, out var name) ? name : $"Subcategory {subCategoryId.Value}";

    private static string DescribeOperationType(short operationType) => operationType switch
    {
        -1 => "Outcome",
        0 => "Transfer",
        1 => "Income",
        _ => $"Unknown ({operationType})"
    };
}
