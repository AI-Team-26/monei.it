using Monei.Core.Data;
using Monei.Core.Entities;
using Monei.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Testcontainers.MsSql;

namespace Monei.Core.Tests;

// Starts a temporary SQL Server container, creates the schema from the EF model,
// then runs repository tests against it. The container is disposed after all tests finish.
public class RegistryEntryRepositoryIntegrationTests
{
    private const string NoteMarker = "__monei_test__";

    private MsSqlContainer sqlContainer = null!;
    private IDbContextFactory<MoneiDbContext> factory = null!;
    private ServiceProvider provider = null!;
    private MoneiDbContext context = null!;

    [OneTimeSetUp]
    public async Task SetUpDatabase()
    {
        sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
        await sqlContainer.StartAsync();

        var connectionString = sqlContainer.GetConnectionString();
        var services = new ServiceCollection();
        services.AddDbContextFactory<MoneiDbContext>(options => options.UseSqlServer(connectionString));
        provider = services.BuildServiceProvider();
        factory = provider.GetRequiredService<IDbContextFactory<MoneiDbContext>>();
        context = factory.CreateDbContext();

        await context.Database.EnsureCreatedAsync();
    }

    [OneTimeTearDown]
    public async Task TearDownDatabase()
    {
        context?.Dispose();
        provider?.Dispose();
        if (sqlContainer != null)
            await sqlContainer.DisposeAsync();
    }

    private static RegistryEntry NewEntry(DateTime date) => new()
    {
        AccountId = 0,
        Amount = 42.50m,
        OperationType = 1,
        CreationDate = DateTime.Now,
        Date = date,
        CategoryId = 0,
        Note = NoteMarker,
        IsTaxDeductible = false,
        IsSpecialEvent = false
    };

    private sealed record ColumnInfo(string ColumnName, string ColumnType);

    [Test]
    public void Model_Matches_Registry_Table_Schema()
    {
        var modelColumns = context.Model
            .FindEntityType(typeof(RegistryEntry))!
            .GetProperties()
            .ToDictionary(p => p.GetColumnName()!, p => p.GetColumnType()!);

        var dbColumns = context.Database
            .SqlQuery<ColumnInfo>(
                $"""
                SELECT
                    c.COLUMN_NAME AS ColumnName,
                    CASE
                        WHEN c.DATA_TYPE IN ('decimal', 'numeric')
                            THEN c.DATA_TYPE + '(' + CAST(c.NUMERIC_PRECISION AS varchar) + ',' + CAST(c.NUMERIC_SCALE AS varchar) + ')'
                        WHEN c.DATA_TYPE IN ('nvarchar', 'varchar', 'nchar', 'char')
                            THEN c.DATA_TYPE + '(' + CAST(c.CHARACTER_MAXIMUM_LENGTH AS varchar) + ')'
                        ELSE c.DATA_TYPE
                    END AS ColumnType
                FROM INFORMATION_SCHEMA.COLUMNS c
                WHERE c.TABLE_NAME = 'Registry'
                """)
            .ToList()
            .ToDictionary(c => c.ColumnName, c => c.ColumnType);

        Assert.That(dbColumns.Keys, Is.SupersetOf(modelColumns.Keys), "Registry table is missing columns the model maps to");

        foreach (var (name, type) in modelColumns)
        {
            Assert.That(dbColumns[name], Is.EqualTo(type), $"Column '{name}' type does not match the model");
        }
    }

    [Test]
    public async Task GetByIdAsync_Returns_The_Entry_With_That_Id()
    {
        var repo = new RegistryEntryRepository(factory);
        var created = await repo.CreateAsync(NewEntry(new DateTime(2025, 6, 15)));

        try
        {
            var found = await repo.GetByIdAsync(created.Id);

            Assert.That(found, Is.Not.Null);
            Assert.That(found!.Id, Is.EqualTo(created.Id));
            Assert.That(found.Date, Is.EqualTo(created.Date));
        }
        finally
        {
            await repo.DeleteAsync(created.Id);
        }
    }

    [Test]
    public async Task GetByIdAsync_Returns_Null_When_No_Entry_Has_That_Id()
    {
        var repo = new RegistryEntryRepository(factory);

        var found = await repo.GetByIdAsync(-1);

        Assert.That(found, Is.Null);
    }

    [Test]
    public async Task UpdateAsync_Saves_The_Changes_To_The_Entry()
    {
        var repo = new RegistryEntryRepository(factory);
        var created = await repo.CreateAsync(NewEntry(new DateTime(2025, 6, 15)));

        try
        {
            created.Amount = 99.99m;
            created.Note = NoteMarker + " updated";
            await repo.UpdateAsync(created);

            var reloaded = await repo.GetByIdAsync(created.Id);
            Assert.That(reloaded!.Amount, Is.EqualTo(99.99m));
            Assert.That(reloaded.Note, Is.EqualTo(NoteMarker + " updated"));
        }
        finally
        {
            await repo.DeleteAsync(created.Id);
        }
    }

    [Test]
    public async Task GetByDateRange_Returns_Entries_In_Range_Including_Boundaries()
    {
        var repo = new RegistryEntryRepository(factory);
        var start = new DateTime(2025, 6, 1);
        var middle = new DateTime(2025, 6, 15);
        var end = new DateTime(2025, 6, 30);
        var ids = new List<int>();

        try
        {
            foreach (var date in new[] { start, middle, end })
            {
                ids.Add((await repo.CreateAsync(NewEntry(date))).Id);
            }

            var result = await repo.GetByDateRangeAsync(start, end);
            var foundDates = result.Where(e => ids.Contains(e.Id)).Select(e => e.Date).ToHashSet();

            Assert.That(foundDates, Is.EquivalentTo(new[] { start, middle, end }));
        }
        finally
        {
            foreach (var id in ids)
            {
                await repo.DeleteAsync(id);
            }
        }
    }

    [Test]
    public async Task GetByDateRange_Excludes_Entries_Outside_Range()
    {
        var repo = new RegistryEntryRepository(factory);
        var id = (await repo.CreateAsync(NewEntry(new DateTime(2025, 6, 15)))).Id;

        try
        {
            var result = await repo.GetByDateRangeAsync(new DateTime(2025, 7, 1), new DateTime(2025, 7, 31));

            Assert.That(result.Any(e => e.Id == id), Is.False);
        }
        finally
        {
            await repo.DeleteAsync(id);
        }
    }
}