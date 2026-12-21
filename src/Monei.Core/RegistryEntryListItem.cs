using Monei.Core.Entities;

namespace Monei.Core;

// One row shown in the registry list. The database has no foreign keys, so
// the category name is resolved by CategoryId from the loaded categories.
public sealed record RegistryEntryListItem(
    DateTime Date,
    decimal Amount,
    string OperationTypeText,
    string CategoryName,
    string Note)
{
    public static IReadOnlyList<RegistryEntryListItem> CreateList(
        IEnumerable<RegistryEntry> entries,
        IEnumerable<Category> categories)
    {
        var namesById = categories.ToDictionary(category => category.Id, category => category.Name);

        return entries
            .OrderByDescending(entry => entry.Date)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new RegistryEntryListItem(
                entry.Date,
                entry.Amount,
                DescribeOperationType(entry.OperationType),
                namesById.TryGetValue(entry.CategoryId, out var name) ? name : $"Category {entry.CategoryId}",
                entry.Note ?? string.Empty))
            .ToList();
    }

    private static string DescribeOperationType(short operationType) => operationType switch
    {
        -1 => "Outcome",
        0 => "Transfer",
        1 => "Income",
        _ => $"Unknown ({operationType})"
    };
}
