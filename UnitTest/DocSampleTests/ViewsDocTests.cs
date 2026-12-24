using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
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

    private partial class ItemTable : StaticDataTable<ItemRecord>;

    private partial class HeroTable : StaticDataTable<HeroRecord>;

    private partial class QuestTable : StaticDataTable<QuestRecord>;

    private sealed partial record QuestReward(QuestRecord Quest, ItemRecord RewardItem);

    private partial class QuestRewardView(GameStaticData.TableSet tables)
        : StaticDataView<GameStaticData.TableSet>(tables)
    {
        private readonly UniqueIndex<int, QuestReward> byQuestId = Build(tables);

        public QuestReward Get(int questId)
        {
            return byQuestId.Get(questId);
        }

        protected override void Validate()
        {
            var rewardByItemId = new Dictionary<int, QuestReward>();
            foreach (var quest in Tables.QuestTable.Records)
            {
                var reward = byQuestId.Get(quest.Id);
                var isFirst = rewardByItemId.TryAdd(reward.RewardItem.Id, reward);
                if (!isFirst)
                {
                    var first = rewardByItemId[reward.RewardItem.Id];
                    throw new InvalidOperationException($"'{reward.RewardItem.Name}' 아이템이 '{first.Quest.Title}' 퀘스트와 '{reward.Quest.Title}' 퀘스트의 보상으로 겹칩니다.");
                }
            }
        }

        private static UniqueIndex<int, QuestReward> Build(GameStaticData.TableSet tableSet)
        {
            var rewards = new List<QuestReward>();
            foreach (var quest in tableSet.QuestTable.Records)
            {
                var rewardItem = tableSet.ItemTable.Get(quest.RewardItemId);
                rewards.Add(new QuestReward(quest, rewardItem));
            }

            return new UniqueIndex<int, QuestReward>(rewards, reward => reward.Quest.Id);
        }
    }

    private partial class GameStaticData(ILogger<GameStaticData> logger)
        : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
    {
        public sealed partial record TableSet(
            ItemTable ItemTable,
            HeroTable HeroTable,
            QuestTable QuestTable);

        public sealed partial record ViewSet(
            QuestRewardView QuestRewardView);
    }

    private const string ItemsCsv =
        """
        Id,Name,Price,Category
        1,Potion,100,Consumable
        2,Sword,5000,Weapon
        3,Shield,4000,Armor
        """;

    private const string ItemsWithNewSwordPriceCsv =
        """
        Id,Name,Price,Category
        1,Potion,100,Consumable
        2,Sword,6000,Weapon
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

    private const string QuestsWithSameRewardCsv =
        """
        Id,Title,RewardItemId
        1,First Steps,2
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

        public partial class ItemTable : StaticDataTable<ItemRecord>;

        public class QuestRewardView(GameStaticData.TableSet tables)
            : StaticDataView<GameStaticData.TableSet>(tables);

        public partial class GameStaticData(ILogger<GameStaticData> logger)
            : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
        {
            public sealed partial record TableSet(
                ItemTable ItemTable);

            public sealed partial record ViewSet(
                QuestRewardView QuestRewardView);
        }
        """;

    [Fact]
    public async Task Load_ThenQueryViews_PrintsWhatTheDocumentShows()
    {
        using var dir = new CsvTestDirectory();
        WriteCsvs(dir, ItemsCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);

        var current = staticData.Current;
        var reward = current.Views.QuestRewardView.Get(2);

        Assert.Equal("Forge a Sword: Sword", $"{reward.Quest.Title}: {reward.RewardItem.Name}");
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

        dir.Write("GameItems.Quests.csv", QuestsWithSameRewardCsv);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        Assert.Equal("하나 이상의 뷰 생성에 실패했습니다. (QuestRewardView { Error = 'Sword' 아이템이 'First Steps' 퀘스트와 'Forge a Sword' 퀘스트의 보상으로 겹칩니다., Sheets = [GameItems.Items, GameItems.Quests] })", ex.Message);
        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Equal("QuestRewardView { Error = 'Sword' 아이템이 'First Steps' 퀘스트와 'Forge a Sword' 퀘스트의 보상으로 겹칩니다., Sheets = [GameItems.Items, GameItems.Quests] }", inner.Message);
        Assert.Equal("'Sword' 아이템이 'First Steps' 퀘스트와 'Forge a Sword' 퀘스트의 보상으로 겹칩니다.", inner.InnerException?.Message);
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
        Assert.Contains(traces, message => message.StartsWith("'QuestRewardView' 뷰 생성 완료 (", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DependencyInjection_ScopeKeepsTablesAndViewsOfOneLoad()
    {
        using var dir = new CsvTestDirectory();
        WriteCsvs(dir, ItemsCsv);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<GameStaticData>();
        services.AddScoped<GameStaticData.TableAndViewSet>(provider => provider.GetRequiredService<GameStaticData>().Current);
        services.AddScoped<GameStaticData.TableSet>(provider => provider.GetRequiredService<GameStaticData.TableAndViewSet>().Tables);
        services.AddScoped<GameStaticData.ViewSet>(provider => provider.GetRequiredService<GameStaticData.TableAndViewSet>().Views);
        services.AddScoped<QuestRewardView>(provider => provider.GetRequiredService<GameStaticData.ViewSet>().QuestRewardView);

        await using var provider = services.BuildServiceProvider();
        var staticData = provider.GetRequiredService<GameStaticData>();
        await staticData.LoadAsync(dir.Path);

        await using var firstScope = provider.CreateAsyncScope();
        var view = firstScope.ServiceProvider.GetRequiredService<QuestRewardView>();

        dir.Write("GameItems.Items.csv", ItemsWithNewSwordPriceCsv);
        await staticData.LoadAsync(dir.Path);

        var tableSetInFirstScope = firstScope.ServiceProvider.GetRequiredService<GameStaticData.TableSet>();
        Assert.Equal(5000, tableSetInFirstScope.ItemTable.Get(2).Price);
        Assert.Equal(5000, view.Get(2).RewardItem.Price);

        await using var secondScope = provider.CreateAsyncScope();
        var newView = secondScope.ServiceProvider.GetRequiredService<QuestRewardView>();
        Assert.Equal(6000, newView.Get(2).RewardItem.Price);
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
            diagnostic.GetMessage(CultureInfo.GetCultureInfo("ko")));
    }

    private static void WriteCsvs(CsvTestDirectory dir, string itemsCsv)
    {
        dir.Write("GameItems.Items.csv", itemsCsv);
        dir.Write("GameItems.Heroes.csv", HeroesCsv);
        dir.Write("GameItems.Quests.csv", QuestsCsv);
    }
}
