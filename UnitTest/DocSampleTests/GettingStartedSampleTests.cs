using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;

namespace UnitTest.DocSampleTests;

// Docs/ko/01-getting-started.md 의 선언을 그대로 옮겨 검증한다. CSV 는 5단계의 세 시트를 추출한 결과와 같다.
public partial class GettingStartedSampleTests
{
    private enum ItemCategory
    {
        Consumable,
        Weapon,
        Armor,
    }

    [StaticDataRecord("GameItems", "Items")]
    private sealed partial record ItemRecord(
        [Key] int Id,
        string Name,
        [Range(0, 1_000_000)] int Price,
        ItemCategory Category);

    [StaticDataRecord("GameItems", "Heroes")]
    private sealed partial record HeroRecord(
        int Id,
        string Name,
        int Level);

    [StaticDataRecord("GameItems", "Quests")]
    private sealed partial record QuestRecord(
        int Id,
        [RegularExpression(@"^.{1,50}$")] string Title,
        int RewardItemId);

    private sealed partial class ItemTable : StaticDataTable<ItemRecord>;

    private sealed partial class HeroTable : StaticDataTable<HeroRecord>;

    private sealed partial class QuestTable : StaticDataTable<QuestRecord>;

    private sealed partial class GameStaticData(ILogger<GameStaticData> logger)
        : StaticDataManager<GameStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            ItemTable ItemTable,
            HeroTable HeroTable,
            QuestTable QuestTable);
    }

    private const string ItemsCsv =
        """
        Id,Name,Price,Category
        1,Potion,100,Consumable
        2,Sword,5000,Weapon
        3,Shield,4000,Armor
        """;

    private const string ItemsWithPriceOutOfRangeCsv =
        """
        Id,Name,Price,Category
        1,Potion,100,Consumable
        2,Sword,2000000,Weapon
        3,Shield,4000,Armor
        """;

    private const string HeroesCsv =
        """
        Id,Name,Level
        1,Knight,10
        2,Archer,8
        """;

    private const string QuestsCsv =
        """
        Id,Title,RewardItemId
        1,First Steps,1
        2,Forge a Sword,2
        """;

    private static readonly string[] ExpectedQuestLines = ["1 First Steps", "2 Forge a Sword"];

    [Fact]
    public async Task Load_ThenQuery_PrintsWhatTheDocumentShows()
    {
        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Items.csv", ItemsCsv);
        dir.Write("GameItems.Heroes.csv", HeroesCsv);
        dir.Write("GameItems.Quests.csv", QuestsCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);

        var tables = staticData.Current;
        var sword = tables.ItemTable.Get(2);
        var questLines = tables.QuestTable.Records
            .Select(quest => $"{quest.Id} {quest.Title}")
            .ToArray();

        Assert.Equal("Sword: 5000", $"{sword.Name}: {sword.Price}");
        Assert.Equal(ExpectedQuestLines, questLines);
        Assert.Equal(2, tables.HeroTable.Records.Length);
    }

    [Fact]
    public async Task Load_PriceOutOfRange_Fails()
    {
        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Items.csv", ItemsWithPriceOutOfRangeCsv);
        dir.Write("GameItems.Heroes.csv", HeroesCsv);
        dir.Write("GameItems.Quests.csv", QuestsCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);

        await Assert.ThrowsAnyAsync<Exception>(() => staticData.LoadAsync(dir.Path));
    }
}
