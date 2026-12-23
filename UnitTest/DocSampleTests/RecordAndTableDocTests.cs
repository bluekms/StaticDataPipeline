using System.Collections.Immutable;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.SourceGeneratorTests;
using UnitTest.Utility;

namespace UnitTest.DocSampleTests;

// Docs/ko/guide-code/01-record-and-table.md 의 선언과 오류 문구를 검증한다.
public sealed partial class RecordAndTableDocTests : IDisposable
{
    public void Dispose()
    {
        korean.Dispose();
    }

    private enum ItemCategory
    {
        Consumable,
        Weapon,
        Armor,
    }

    [StaticDataRecord("GameItems", "Items")]
    private sealed partial record ItemRecord(
        [Key] int Id,
        [ColumnName("ItemName")] string Name,
        [Range(0, 1_000_000)] int Price,
        ItemCategory Category,
        [NullString("-")] string? Description);

    [StaticDataRecord("GameItems", "Heroes", "B3")]
    private sealed partial record HeroRecord(
        [Key] int Id,
        string Name,
        int Level);

    private partial class ItemTable : StaticDataTable<ItemRecord>
    {
        private readonly UniqueIndex<string, ItemRecord> byName;
        private readonly MultiIndex<ItemCategory, ItemRecord> byCategory;

        public ItemTable(ImmutableArray<ItemRecord> records)
            : base(records)
        {
            byName = new UniqueIndex<string, ItemRecord>(records, x => x.Name);
            byCategory = new MultiIndex<ItemCategory, ItemRecord>(records, x => x.Category);
        }

        public ItemRecord GetByName(string name)
        {
            return byName.Get(name);
        }

        public IReadOnlyList<ItemRecord> GetByCategory(ItemCategory category)
        {
            return byCategory.Get(category);
        }

        protected override void Validate()
        {
            foreach (var category in Enum.GetValues<ItemCategory>())
            {
                if (!Records.Any(x => x.Category == category))
                {
                    throw new InvalidOperationException($"'{category}' 분류의 아이템이 없습니다.");
                }
            }
        }
    }

    [NoKeyIndex]
    private partial class HeroTable : StaticDataTable<HeroRecord>;

    private partial class GameStaticData(ILogger<GameStaticData> logger)
        : StaticDataManager<GameStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            ItemTable ItemTable,
            HeroTable HeroTable);
    }

    private const string ItemsCsv =
        """
        Id,ItemName,Price,Category,Description
        1,Potion,100,Consumable,Heals 50 HP
        2,Sword,5000,Weapon,-
        3,Shield,4000,Armor,-
        4,Axe,6000,Weapon,-
        """;

    private const string ItemsWithDuplicateNameCsv =
        """
        Id,ItemName,Price,Category,Description
        1,Potion,100,Consumable,-
        2,Sword,5000,Weapon,-
        3,Shield,4000,Armor,-
        4,Sword,6000,Weapon,-
        """;

    private const string ItemsWithoutArmorCsv =
        """
        Id,ItemName,Price,Category,Description
        1,Potion,100,Consumable,-
        2,Sword,5000,Weapon,-
        """;

    private const string HeroesCsv =
        """
        Id,Name,Level
        1,Knight,10
        2,Archer,8
        """;

    // language=C#
    private const string DiagnosticHeader =
        """
        using System.Collections.Immutable;
        using Microsoft.Extensions.Logging;
        using Sdp.Attributes;
        using Sdp.Manager;
        using Sdp.Table;

        """;

    private static readonly int[] ExpectedWeaponIds = [2, 4];

    private readonly KoreanUiCulture korean = new();

    [Fact]
    public async Task Load_ReadsRenamedColumnAndNullString()
    {
        var tables = await LoadAsync(ItemsCsv);

        var potion = tables.ItemTable.Get(1);
        var sword = tables.ItemTable.Get(2);

        Assert.Equal("Potion", potion.Name);
        Assert.Equal("Heals 50 HP", potion.Description);
        Assert.Null(sword.Description);
        Assert.Equal(4, tables.ItemTable.Records.Length);
    }

    [Fact]
    public async Task TryGet_ByMissingKey_ReturnsFalse()
    {
        var tables = await LoadAsync(ItemsCsv);

        var found = tables.ItemTable.TryGet(99, out var item);

        Assert.False(found);
        Assert.Null(item);
    }

    [Fact]
    public async Task Get_ByMissingKey_ThrowsWithDocumentedMessage()
    {
        var tables = await LoadAsync(ItemsCsv);

        var ex = Assert.Throws<KeyNotFoundException>(() => tables.ItemTable.Get(99));

        Assert.Equal("'ItemRecord'에서 '99' 키를 찾을 수 없습니다.", ex.Message);
    }

    [Fact]
    public async Task Indexes_FindByNameAndByCategory()
    {
        var tables = await LoadAsync(ItemsCsv);

        var shield = tables.ItemTable.GetByName("Shield");
        var weapons = tables.ItemTable.GetByCategory(ItemCategory.Weapon);

        Assert.Equal(3, shield.Id);
        Assert.Equal(ExpectedWeaponIds, weapons.Select(x => x.Id).ToArray());
    }

    [Fact]
    public void NoKeyIndex_TableHasNoGetOrTryGet()
    {
        Assert.Null(typeof(HeroTable).GetMethod("Get"));
        Assert.Null(typeof(HeroTable).GetMethod("TryGet"));
        Assert.NotNull(typeof(ItemTable).GetMethod("Get"));
    }

    [Fact]
    public async Task Load_DuplicateNameInUniqueIndex_FailsWithDocumentedMessage()
    {
        var ex = await Assert.ThrowsAsync<AggregateException>(() => LoadAsync(ItemsWithDuplicateNameCsv));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.IsType<InvalidOperationException>(inner);
        Assert.Equal("'ItemRecord'에 'Sword' 키가 중복되어 있습니다.", inner.Message);
    }

    [Fact]
    public async Task Load_ValidateThrows_Fails()
    {
        var ex = await Assert.ThrowsAsync<AggregateException>(() => LoadAsync(ItemsWithoutArmorCsv));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.IsType<InvalidOperationException>(inner);
        Assert.Equal("'Armor' 분류의 아이템이 없습니다.", inner.Message);
    }

    [Theory]
    [InlineData("SDP0001", "[StaticDataRecord(\"GameItems\", \"Items\")] public sealed record ItemRecord([Key] int Id, string Name);", "[StaticDataRecord] 를 붙인 'ItemRecord' 레코드는 partial 로 선언해야 합니다")]
    [InlineData("SDP0203", "[StaticDataRecord(\"GameItems\", \"Items\")] public sealed partial record ItemRecord([Key] int Id, string Name); public class ItemTable(ImmutableArray<ItemRecord> records) : StaticDataTable<ItemRecord>(records); public partial class GameStaticData(ILogger logger) : StaticDataManager<GameStaticData.TableSet>(logger) { public sealed partial record TableSet(ItemTable ItemTable); }", "StaticDataTable 을 상속한 'ItemTable' 테이블은 partial 로 선언해야 합니다")]
    [InlineData("SDP0232", "[StaticDataRecord(\"GameItems\", \"Items\")] public sealed partial record ItemRecord([Key] int Id, string Name); public abstract class CountedTable<TRecord>(ImmutableArray<TRecord> records) : StaticDataTable<TRecord>(records); public sealed partial class ItemTable(ImmutableArray<ItemRecord> records) : CountedTable<ItemRecord>(records);", "'ItemTable' 테이블은 StaticDataTable 을 직접 상속해야 합니다. 'CountedTable<ItemRecord>' 타입을 거쳐 상속할 수 없습니다.")]
    [InlineData("SDP0016", "[StaticDataRecord(\"GameItems\", \"Items\")] public sealed partial record ItemRecord([Key] int Id, [Range(1, 9)] string Name);", "레코드 'ItemRecord'의 파라미터 'Name': 'string' 타입에는 [Range] Attribute 를 붙일 수 없습니다")]
    public void Build_DeclarationMistake_ReportsDocumentedMessage(
        string diagnosticId,
        string source,
        string expectedMessage)
    {
        var messages = SourceGeneratorTestHelper.Run(DiagnosticHeader + source)
            .Results
            .SelectMany(r => r.Diagnostics)
            .Where(d => d.Id == diagnosticId)
            .Select(d => d.GetMessage(CultureInfo.GetCultureInfo("ko")))
            .ToList();

        Assert.Contains(expectedMessage, messages);
    }

    [Fact]
    public void Build_NullableWithoutNullString_ReportsSdp0004()
    {
        const string Source = "[StaticDataRecord(\"GameItems\", \"Items\")] public sealed partial record ItemRecord([Key] int Id, string? Description);";

        var ids = SourceGeneratorTestHelper.Run(DiagnosticHeader + Source)
            .Results
            .SelectMany(r => r.Diagnostics)
            .Select(d => d.Id)
            .ToList();

        Assert.Contains("SDP0004", ids);
    }

    private static async Task<GameStaticData.TableSet> LoadAsync(string itemsCsv)
    {
        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Items.csv", itemsCsv);
        dir.Write("GameItems.Heroes.csv", HeroesCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);

        return staticData.Current;
    }
}
