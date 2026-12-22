using Monei.Core;
using Monei.Core.Entities;
using NUnit.Framework;

namespace Monei.Core.Tests;

[TestFixture]
public class RegistryEntryListItemTests
{
    private static RegistryEntry Entry(int id, DateTime date, short operationType, int categoryId, string? note = null, int? subCategoryId = null) => new()
    {
        Id = id,
        Date = date,
        Amount = 10m + id,
        OperationType = operationType,
        CategoryId = categoryId,
        SubCategoryId = subCategoryId,
        Note = note
    };

    [Test]
    public void CreateList_MapsOperationTypesAndCategoryNames()
    {
        var categories = new[] { new Category { Id = 2, Name = "Food" } };
        var entries = new[]
        {
            Entry(1, new DateTime(2025, 6, 1), -1, 2, "Lunch"),
            Entry(2, new DateTime(2025, 6, 2), 0, 2),
            Entry(3, new DateTime(2025, 6, 3), 1, 2),
            Entry(4, new DateTime(2025, 6, 4), 7, 2)
        };

        var rows = RegistryEntryListItem.CreateList(entries, categories);

        Assert.That(rows.Select(r => r.OperationTypeText), Is.EqualTo(new[] { "Unknown (7)", "Income", "Transfer", "Outcome" }));
        Assert.That(rows.All(r => r.CategoryName == "Food"), Is.True);
        Assert.That(rows.Single(r => r.Date == new DateTime(2025, 6, 1)).Note, Is.EqualTo("Lunch"));
        Assert.That(rows.Single(r => r.Date == new DateTime(2025, 6, 2)).Note, Is.EqualTo(string.Empty));
    }

    [Test]
    public void CreateList_MapsSubCategoryNames()
    {
        var categories = new[] { new Category { Id = 2, Name = "Food" } };
        var subcategories = new[] { new Subcategory { Id = 5, Name = "Groceries" } };
        var entries = new[]
        {
            Entry(1, new DateTime(2025, 6, 1), -1, 2, subCategoryId: 5),
            Entry(2, new DateTime(2025, 6, 2), -1, 2),
            Entry(3, new DateTime(2025, 6, 3), -1, 2, subCategoryId: 99)
        };

        var rows = RegistryEntryListItem.CreateList(entries, categories, subcategories);

        Assert.That(rows.Single(r => r.Date == new DateTime(2025, 6, 1)).SubCategoryName, Is.EqualTo("Groceries"));
        Assert.That(rows.Single(r => r.Date == new DateTime(2025, 6, 2)).SubCategoryName, Is.EqualTo(string.Empty));
        Assert.That(rows.Single(r => r.Date == new DateTime(2025, 6, 3)).SubCategoryName, Is.EqualTo("Subcategory 99"));
    }

    [Test]
    public void CreateList_SortsNewestFirst_ThenByIdDescending()
    {
        var entries = new[]
        {
            Entry(1, new DateTime(2025, 6, 1), 1, 9),
            Entry(3, new DateTime(2025, 6, 1), 1, 9),
            Entry(2, new DateTime(2025, 6, 2), 1, 9)
        };

        var rows = RegistryEntryListItem.CreateList(entries, Array.Empty<Category>());

        Assert.That(rows.Select(r => r.Amount), Is.EqualTo(new[] { 12m, 13m, 11m }));
    }

    [Test]
    public void CreateList_FallsBackToCategoryId_WhenCategoryIsMissing()
    {
        var rows = RegistryEntryListItem.CreateList(
            new[] { Entry(1, new DateTime(2025, 6, 1), 1, 42) },
            Array.Empty<Category>());

        Assert.That(rows.Single().CategoryName, Is.EqualTo("Category 42"));
    }
}
