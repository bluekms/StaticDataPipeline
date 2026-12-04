using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.DocSampleTests;

// Docs/ko/03-usage/05-static-data-manager.md 와 06-foreign-keys.md 의 예제를 검증한다.
// ItemRecord 에는 문서의 파라미터에 더해 날짜, 한 셀 컬렉션, nullable 파라미터를 두어 함께 본다.
public partial class ComplexRecordAndManagerSampleTests(ITestOutputHelper testOutputHelper)
{
    [StaticDataRecord("GameItems", "Categories")]
    private sealed partial record CategoryRecord(
        int Id,
        string Name,
        bool IsConsumable);

    [StaticDataRecord("GameItems", "Items")]
    private sealed partial record ItemRecord(
        int Id,
        string Name,
        [ForeignKey("CategoryTable", "Id")] int CategoryId,
        [Range(0, 1_000_000)] int Price,
        [DateTimeFormat("yyyy-MM-dd")] DateTime ReleaseDate,
        [SingleColumnCollection(",")][CountRange(1, 5)] ImmutableArray<string> Tags,
        [RegularExpression(@"^icons/[a-z]+\.png$")] string IconPath,
        [NullString("NULL")] string? Description);

    private sealed partial class CategoryTable(ImmutableArray<CategoryRecord> records)
        : StaticDataTable<CategoryRecord>(records);

    private sealed partial class ItemTable(ImmutableArray<ItemRecord> records)
        : StaticDataTable<ItemRecord>(records);

    private sealed partial class GameStaticData(ILogger logger)
        : StaticDataManager<GameStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            CategoryTable CategoryTable,
            ItemTable ItemTable);
    }

    private const string CategoriesCsv =
        """
        Id,Name,IsConsumable
        1,Weapon,false
        2,Armor,false
        3,Consumable,true
        """;

    private const string ItemsCsv =
        """
        Id,Name,CategoryId,Price,ReleaseDate,Tags,IconPath,Description
        1,Iron Sword,1,5000,2026-01-15,"melee,iron",icons/iron.png,NULL
        2,Steel Sword,1,8000,2026-03-10,"melee,steel",icons/steel.png,Stronger edge
        3,Potion,3,100,2026-01-01,"heal,consumable",icons/potion.png,Heals 50 HP
        """;

    private const string ItemsWithBrokenFkCsv =
        """
        Id,Name,CategoryId,Price,ReleaseDate,Tags,IconPath,Description
        1,Iron Sword,1,5000,2026-01-15,"melee,iron",icons/iron.png,NULL
        2,Mystery,99,5000,2026-03-10,unknown,icons/mystery.png,NULL
        """;

    [Fact]
    public async Task Load_ValidData_PopulatesBothTables()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ComplexRecordAndManagerSampleTests>() is not TestOutputLogger<ComplexRecordAndManagerSampleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Categories.csv", CategoriesCsv);
        dir.Write("GameItems.Items.csv", ItemsCsv);

        var game = new GameStaticData(logger);
        await game.LoadAsync(dir.Path);

        var tables = game.Current;
        Assert.NotNull(tables);
        Assert.Equal(3, tables.CategoryTable.Records.Length);
        Assert.Equal(3, tables.ItemTable.Records.Length);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public async Task Load_ParsesDateTimeWithFormat()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ComplexRecordAndManagerSampleTests>() is not TestOutputLogger<ComplexRecordAndManagerSampleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Categories.csv", CategoriesCsv);
        dir.Write("GameItems.Items.csv", ItemsCsv);

        var game = new GameStaticData(logger);
        await game.LoadAsync(dir.Path);

        var tables = game.Current;
        Assert.NotNull(tables);
        var iron = tables.ItemTable.Records.First(x => x.Id == 1);

        Assert.Equal(new DateTime(2026, 1, 15), iron.ReleaseDate);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public async Task Load_SingleColumnCollection_SplitsTags()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ComplexRecordAndManagerSampleTests>() is not TestOutputLogger<ComplexRecordAndManagerSampleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Categories.csv", CategoriesCsv);
        dir.Write("GameItems.Items.csv", ItemsCsv);

        var game = new GameStaticData(logger);
        await game.LoadAsync(dir.Path);

        var tables = game.Current;
        Assert.NotNull(tables);
        var iron = tables.ItemTable.Records.First(x => x.Id == 1);

        Assert.Equal(2, iron.Tags.Length);
        Assert.Equal("melee", iron.Tags[0]);
        Assert.Equal("iron", iron.Tags[1]);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public async Task Load_NullStringMapsToNull()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ComplexRecordAndManagerSampleTests>() is not TestOutputLogger<ComplexRecordAndManagerSampleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Categories.csv", CategoriesCsv);
        dir.Write("GameItems.Items.csv", ItemsCsv);

        var game = new GameStaticData(logger);
        await game.LoadAsync(dir.Path);

        var tables = game.Current;
        Assert.NotNull(tables);
        var iron = tables.ItemTable.Records.First(x => x.Id == 1);
        var steel = tables.ItemTable.Records.First(x => x.Id == 2);

        Assert.Null(iron.Description);
        Assert.Equal("Stronger edge", steel.Description);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public async Task Load_BrokenForeignKey_ThrowsAggregateException()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ComplexRecordAndManagerSampleTests>() is not TestOutputLogger<ComplexRecordAndManagerSampleTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Categories.csv", CategoriesCsv);
        dir.Write("GameItems.Items.csv", ItemsWithBrokenFkCsv);

        var game = new GameStaticData(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(
            () => game.LoadAsync(dir.Path));

        Assert.Single(ex.InnerExceptions);
        var message = ex.InnerExceptions[0].Message;
        Assert.Contains("'GameItems'", message, StringComparison.Ordinal);
        Assert.Contains("'Items'", message, StringComparison.Ordinal);
        Assert.Contains("'ItemRecord.CategoryId'", message, StringComparison.Ordinal);
        Assert.Contains("'99'", message, StringComparison.Ordinal);
        Assert.Contains("'CategoryTable.Id'", message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }
}
