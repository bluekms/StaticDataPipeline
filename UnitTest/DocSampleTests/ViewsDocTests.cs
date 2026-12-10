using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using Sdp.View;
using UnitTest.SourceGeneratorTests;
using UnitTest.Utility;

namespace UnitTest.DocSampleTests;

// Docs/ko/guide-code/04-views.md 의 선언과 오류 문구를 검증한다.
public partial class ViewsDocTests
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
        [ForeignKey("ItemTable", "Id")] int RewardItemId);

    private sealed partial class ItemTable : StaticDataTable<ItemRecord>;

    private sealed partial class HeroTable : StaticDataTable<HeroRecord>;

    private sealed partial class QuestTable : StaticDataTable<QuestRecord>;

    private sealed partial record QuestReward(QuestRecord Quest, ItemRecord RewardItem);

    private sealed partial class QuestRewardView(GameStaticData.TableSet tables)
        : StaticDataView<GameStaticData.TableSet>(tables)
    {
        private readonly UniqueIndex<QuestReward, int> byQuestId = Build(tables);

        public QuestReward Get(int questId)
        {
            return byQuestId.Get(questId);
        }

        private static UniqueIndex<QuestReward, int> Build(GameStaticData.TableSet tableSet)
        {
            var rewards = new List<QuestReward>();
            foreach (var quest in tableSet.QuestTable.Records)
            {
                var rewardItem = tableSet.ItemTable.Get(quest.RewardItemId);
                rewards.Add(new QuestReward(quest, rewardItem));
            }

            return new UniqueIndex<QuestReward, int>(rewards, reward => reward.Quest.Id);
        }
    }

    private sealed partial class ItemsByCategoryView(GameStaticData.TableSet tables)
        : StaticDataView<GameStaticData.TableSet>(tables)
    {
        private readonly MultiIndex<ItemRecord, ItemCategory> byCategory = new(tables.ItemTable.Records, item => item.Category);

        public IReadOnlyList<ItemRecord> Get(ItemCategory category)
        {
            return byCategory.Get(category);
        }

        protected override void Validate()
        {
            if (byCategory.Get(ItemCategory.Weapon).Count == 0)
            {
                throw new InvalidOperationException("Weapon 분류의 아이템이 없습니다.");
            }
        }
    }

    private sealed partial class GameStaticData(ILogger<GameStaticData> logger)
        : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
    {
        public sealed partial record TableSet(
            ItemTable ItemTable,
            HeroTable HeroTable,
            QuestTable QuestTable);

        public sealed partial record ViewSet(
            QuestRewardView QuestRewardView,
            ItemsByCategoryView ItemsByCategoryView);
    }

    private const string ItemsCsv =
        """
        Id,Name,Price,Category
        1,Potion,100,Consumable
        2,Sword,5000,Weapon
        3,Shield,4000,Armor
        """;

    private const string ItemsWithoutWeaponCsv =
        """
        Id,Name,Price,Category
        1,Potion,100,Consumable
        2,Buckler,5000,Armor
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

    // language=C#
    private const string ViewWithoutPartialSource =
        """
        using Microsoft.Extensions.Logging;
        using Sdp.Attributes;
        using Sdp.Manager;
        using Sdp.Table;
        using Sdp.View;

        [StaticDataRecord("GameItems", "Items")]
        public sealed partial record ItemRecord(
            [Key] int Id,
            string Name);

        public sealed partial class ItemTable : StaticDataTable<ItemRecord>;

        public sealed class QuestRewardView(GameStaticData.TableSet tables)
            : StaticDataView<GameStaticData.TableSet>(tables);

        public sealed partial class GameStaticData(ILogger<GameStaticData> logger)
            : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
        {
            public sealed partial record TableSet(
                ItemTable ItemTable);

            public sealed partial record ViewSet(
                QuestRewardView QuestRewardView);
        }
        """;

    private static readonly string[] ExpectedWeaponLines = ["2 Sword"];

    [Fact]
    public async Task Load_ThenQueryViews_PrintsWhatTheDocumentShows()
    {
        using var dir = new CsvTestDirectory();
        WriteCsvs(dir, ItemsCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);

        var current = staticData.Current;
        var reward = current.Views.QuestRewardView.Get(2);
        var weaponLines = current.Views.ItemsByCategoryView.Get(ItemCategory.Weapon)
            .Select(item => FormattableString.Invariant($"{item.Id} {item.Name}"))
            .ToArray();

        Assert.Equal("Forge a Sword: Sword", $"{reward.Quest.Title}: {reward.RewardItem.Name}");
        Assert.Equal(ExpectedWeaponLines, weaponLines);
        Assert.Equal(2, current.Tables.HeroTable.Records.Length);
    }

    [Fact]
    public async Task Reload_RebuildsViewsWithTables()
    {
        using var dir = new CsvTestDirectory();
        WriteCsvs(dir, ItemsCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);
        var first = staticData.Current;

        await staticData.LoadAsync(dir.Path);
        var second = staticData.Current;

        Assert.NotSame(first, second);
        Assert.NotSame(first.Tables, second.Tables);
        Assert.NotSame(first.Views.QuestRewardView, second.Views.QuestRewardView);
        Assert.NotSame(first.Views.ItemsByCategoryView, second.Views.ItemsByCategoryView);
    }

    [Fact]
    public async Task Load_ViewValidateFails_ThrowsAggregateAndKeepsCurrent()
    {
        using var korean = new KoreanUiCulture();
        using var dir = new CsvTestDirectory();
        WriteCsvs(dir, ItemsCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);
        var before = staticData.Current;

        dir.Write("GameItems.Items.csv", ItemsWithoutWeaponCsv);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        Assert.Equal("하나 이상의 뷰 빌드에 실패했습니다. (Weapon 분류의 아이템이 없습니다.)", ex.Message);
        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Equal("Weapon 분류의 아이템이 없습니다.", inner.Message);
        Assert.Same(before, staticData.Current);
    }

    [Fact]
    public async Task Load_LogsEachViewBuild()
    {
        using var korean = new KoreanUiCulture();
        using var dir = new CsvTestDirectory();
        WriteCsvs(dir, ItemsCsv);
        var logger = new ConcurrentTestLogger<GameStaticData>();

        var staticData = new GameStaticData(logger);
        await staticData.LoadAsync(dir.Path);

        var traces = logger.Logs
            .Where(log => log.LogLevel == LogLevel.Trace)
            .Select(log => log.Message)
            .ToList();
        Assert.Contains(traces, message => message.StartsWith("'QuestRewardView' 뷰 빌드 완료 (", StringComparison.Ordinal));
    }

    [Fact]
    public void Build_ViewWithoutPartial_ReportsSDP0303()
    {
        var diagnostics = SourceGeneratorTestHelper.Run(ViewWithoutPartialSource)
            .Results
            .SelectMany(result => result.Diagnostics)
            .Where(diagnostic => diagnostic.Id == "SDP0303")
            .ToList();

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(
            "StaticDataView 를 상속한 'QuestRewardView' 뷰는 partial 로 선언해야 합니다",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    private static void WriteCsvs(CsvTestDirectory dir, string itemsCsv)
    {
        dir.Write("GameItems.Items.csv", itemsCsv);
        dir.Write("GameItems.Heroes.csv", HeroesCsv);
        dir.Write("GameItems.Quests.csv", QuestsCsv);
    }
}
