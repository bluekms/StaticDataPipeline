using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.SourceGeneratorTests;
using UnitTest.Utility;

namespace UnitTest.DocSampleTests;

// Docs/ko/guide-code/02-foreign-keys.md 의 선언과 오류 문구를 그대로 옮겨 검증한다.
public partial class ForeignKeysDocTests
{
    private enum RewardKind
    {
        Item,
        Currency,
        Exp,
    }

    [StaticDataRecord("GameItems", "Items")]
    private sealed partial record ItemRecord(
        [Key] int Id,
        string Name);

    [StaticDataRecord("GameItems", "Currencies")]
    private sealed partial record CurrencyRecord(
        [Key] int Id,
        string Name);

    [StaticDataRecord("GameItems", "Heroes")]
    private sealed partial record HeroRecord(
        int Id,
        string Name,
        [SingleColumnCollection(",")][ForeignKey("ItemTable", "Id")] ImmutableArray<int> StartItemIds);

    [StaticDataRecord("GameItems", "Quests")]
    private sealed partial record QuestRecord(
        int Id,
        string Title,
        [ForeignKey("ItemTable", "Id")] int RewardItemId,
        [NullString("-")][ForeignKey("QuestTable", "Id")] int? PrevQuestId);

    [StaticDataRecord("GameItems", "Rewards")]
    private sealed partial record RewardRecord(
        [Key] int Id,
        RewardKind Kind,
        [SwitchForeignKey(nameof(Kind), "Item", "ItemTable", "Id")]
        [SwitchForeignKey(nameof(Kind), "Currency", "CurrencyTable", "Id")]
        int TargetId,
        int Amount);

    private sealed partial class ItemTable : StaticDataTable<ItemRecord>;

    private sealed partial class CurrencyTable : StaticDataTable<CurrencyRecord>;

    private sealed partial class HeroTable : StaticDataTable<HeroRecord>;

    private sealed partial class QuestTable : StaticDataTable<QuestRecord>;

    private sealed partial class RewardTable : StaticDataTable<RewardRecord>;

    private sealed partial class GameStaticData(ILogger<GameStaticData> logger)
        : StaticDataManager<GameStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            ItemTable ItemTable,
            CurrencyTable CurrencyTable,
            HeroTable HeroTable,
            QuestTable QuestTable,
            RewardTable RewardTable);
    }

    private const string ItemsCsv =
        """
        Id,Name
        1,Potion
        2,Sword
        3,Shield
        """;

    private const string CurrenciesCsv =
        """
        Id,Name
        1,Gold
        2,Gem
        """;

    private const string HeroesCsv =
        """
        Id,Name,StartItemIds
        1,Knight,"2,3"
        2,Archer,1
        """;

    private const string HeroesWithMissingItemCsv =
        """
        Id,Name,StartItemIds
        1,Knight,"2,7"
        2,Archer,1
        """;

    private const string QuestsCsv =
        """
        Id,Title,RewardItemId,PrevQuestId
        1,First Steps,1,-
        2,Forge a Sword,2,1
        """;

    private const string QuestsWithMissingItemCsv =
        """
        Id,Title,RewardItemId,PrevQuestId
        1,First Steps,1,-
        2,Forge a Sword,9,1
        """;

    private const string RewardsCsv =
        """
        Id,Kind,TargetId,Amount
        1,Item,1,10
        2,Currency,1,500
        3,Item,2,1
        """;

    private const string RewardsWithMissingCurrencyCsv =
        """
        Id,Kind,TargetId,Amount
        1,Item,1,10
        2,Currency,1,500
        3,Item,2,1
        4,Currency,9,100
        """;

    private const string RewardsWithUnmatchedKindCsv =
        """
        Id,Kind,TargetId,Amount
        1,Item,1,10
        5,Exp,1,300
        """;

    // language=C#
    private const string WrongTargetTableSource =
        """
        using Microsoft.Extensions.Logging;
        using Sdp.Attributes;
        using Sdp.Manager;
        using Sdp.Table;

        [StaticDataRecord("GameItems", "Items")]
        public sealed partial record ItemRecord(
            [Key] int Id,
            string Name);

        [StaticDataRecord("GameItems", "Quests")]
        public sealed partial record QuestRecord(
            int Id,
            string Title,
            [ForeignKey("ItemsTable", "Id")] int RewardItemId);

        public sealed partial class ItemTable : StaticDataTable<ItemRecord>;

        public sealed partial class QuestTable : StaticDataTable<QuestRecord>;

        public sealed partial class GameStaticData(ILogger<GameStaticData> logger)
            : StaticDataManager<GameStaticData.TableSet>(logger)
        {
            public sealed partial record TableSet(
                ItemTable ItemTable,
                QuestTable QuestTable);
        }
        """;

    [Fact]
    public async Task Load_ValidReferences_Succeeds()
    {
        var staticData = await LoadAsync(HeroesCsv, QuestsCsv, RewardsCsv);

        var tables = staticData.Current;
        Assert.Equal(2, tables.QuestTable.Records.Length);
        Assert.Null(tables.QuestTable.Records[0].PrevQuestId);
        Assert.Equal(1, tables.QuestTable.Records[1].PrevQuestId);
        Assert.Equal(3, tables.RewardTable.Records.Length);
    }

    [Fact]
    public async Task Load_MissingForeignKeyValue_ReportsSheetAndValue()
    {
        var exception = await LoadAndCatchAsync(HeroesCsv, QuestsWithMissingItemCsv, RewardsCsv);

        Assert.StartsWith("외래 키 검증에 실패했습니다.", exception.Message, StringComparison.Ordinal);
        var inner = Assert.Single(exception.InnerExceptions);
        Assert.IsType<InvalidOperationException>(inner);
        Assert.Equal(
            "'GameItems' Excel 파일의 'Quests' 시트: 'QuestRecord.RewardItemId'의 '9' 값이 'ItemTable.Id'에 없습니다.",
            inner.Message);
    }

    [Fact]
    public async Task Load_MissingCollectionElement_ReportsElementIndex()
    {
        var exception = await LoadAndCatchAsync(HeroesWithMissingItemCsv, QuestsCsv, RewardsCsv);

        var inner = Assert.Single(exception.InnerExceptions);
        Assert.Equal(
            "'GameItems' Excel 파일의 'Heroes' 시트: 'HeroRecord.StartItemIds[1]'의 '7' 값이 'ItemTable.Id'에 없습니다.",
            inner.Message);
    }

    [Fact]
    public async Task Load_MissingSwitchForeignKeyValue_ReportsKeyAndCondition()
    {
        var exception = await LoadAndCatchAsync(HeroesCsv, QuestsCsv, RewardsWithMissingCurrencyCsv);

        var inner = Assert.Single(exception.InnerExceptions);
        Assert.Equal(
            "'GameItems' Excel 파일의 'Rewards' 시트: 'RewardRecord[Id=4].TargetId'의 '9' 값이 'CurrencyTable.Id'에 없습니다('Kind' 컬럼의 값이 'Currency'일 때).",
            inner.Message);
    }

    [Fact]
    public async Task Load_UnmatchedSwitchCondition_ReportsConditionValue()
    {
        var exception = await LoadAndCatchAsync(HeroesCsv, QuestsCsv, RewardsWithUnmatchedKindCsv);

        var inner = Assert.Single(exception.InnerExceptions);
        Assert.Equal(
            "'GameItems' Excel 파일의 'Rewards' 시트: 'RewardRecord[Id=5].TargetId': 'Kind' 컬럼의 'Exp' 값과 맞는 [SwitchForeignKey] 조건이 없습니다.",
            inner.Message);
    }

    [Fact]
    public void Build_WrongTargetTableName_ReportsSDP0205()
    {
        var diagnostics = SourceGeneratorTestHelper.Run(WrongTargetTableSource)
            .Results
            .SelectMany(result => result.Diagnostics)
            .Where(diagnostic => diagnostic.Id == "SDP0205")
            .ToList();

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "레코드 'QuestRecord'의 파라미터 'RewardItemId': 외래 키 타겟인 'ItemsTable' 파라미터를 TableSet 에서 찾을 수 없습니다",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    private static async Task<GameStaticData> LoadAsync(string heroesCsv, string questsCsv, string rewardsCsv)
    {
        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Items.csv", ItemsCsv);
        dir.Write("GameItems.Currencies.csv", CurrenciesCsv);
        dir.Write("GameItems.Heroes.csv", heroesCsv);
        dir.Write("GameItems.Quests.csv", questsCsv);
        dir.Write("GameItems.Rewards.csv", rewardsCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);

        return staticData;
    }

    // 문서의 오류 예가 한글이라 문구 언어를 한국어로 고정하고 끝나면 되돌린다.
    private static async Task<AggregateException> LoadAndCatchAsync(string heroesCsv, string questsCsv, string rewardsCsv)
    {
        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ko");
        try
        {
            return await Assert.ThrowsAsync<AggregateException>(() => LoadAsync(heroesCsv, questsCsv, rewardsCsv));
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }
    }
}
