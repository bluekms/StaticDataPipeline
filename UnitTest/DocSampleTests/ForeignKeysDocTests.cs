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

// Docs/ko/guide-code/02-foreign-keys.md 의 선언과 오류 문구를 검증한다.
public partial class ForeignKeysDocTests
{
    private enum RewardKind
    {
        Item,
        Currency,
        Exp,
    }

    private enum SkillId
    {
        Fireball = 1001,
        Heal = 1002,
    }

    [StaticDataRecord("GameItems", "Skills")]
    private sealed partial record SkillRecord(
        [Key] SkillId Id,
        string Name);

    [StaticDataRecord("GameItems", "SkillBooks")]
    private sealed partial record SkillBookRecord(
        int Id,
        [ForeignKey("SkillTable", "Id")] SkillId Skill,
        [ForeignKey("SkillTable", "Id")] int SkillNumber,
        [ForeignKey("SkillTable", "Id")] string SkillName);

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

    private partial class ItemTable : StaticDataTable<ItemRecord>;

    private partial class CurrencyTable : StaticDataTable<CurrencyRecord>;

    private partial class HeroTable : StaticDataTable<HeroRecord>;

    private partial class QuestTable : StaticDataTable<QuestRecord>;

    private partial class RewardTable : StaticDataTable<RewardRecord>;

    private partial class SkillTable : StaticDataTable<SkillRecord>;

    private partial class SkillBookTable : StaticDataTable<SkillBookRecord>;

    private partial class GameStaticData(ILogger<GameStaticData> logger)
        : StaticDataManager<GameStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            ItemTable ItemTable,
            CurrencyTable CurrencyTable,
            HeroTable HeroTable,
            QuestTable QuestTable,
            RewardTable RewardTable,
            SkillTable SkillTable,
            SkillBookTable SkillBookTable);
    }

    private const string SkillsCsv =
        """
        Id,Name
        Fireball,Fire Ball
        Heal,Heal
        """;

    // 문서의 표대로 enum 컬럼에는 이름을, int 컬럼에는 숫자를, string 컬럼에는 이름이나 숫자를 적는다.
    private const string SkillBooksCsv =
        """
        Id,Skill,SkillNumber,SkillName
        1,Heal,1002,Heal
        2,Fireball,1001,1002
        """;

    private const string SkillBooksWithMissingNameCsv =
        """
        Id,Skill,SkillNumber,SkillName
        1,Heal,1002,Meteor
        """;

    private const string SkillBooksWithLowercaseNameCsv =
        """
        Id,Skill,SkillNumber,SkillName
        1,Heal,1002,heal
        """;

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

        public partial class ItemTable : StaticDataTable<ItemRecord>;

        public partial class QuestTable : StaticDataTable<QuestRecord>;

        public partial class GameStaticData(ILogger<GameStaticData> logger)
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
        Assert.Equal(2, tables.SkillBookTable.Records.Length);
        Assert.Equal("1002", tables.SkillBookTable.Records[1].SkillName);
    }

    [Fact]
    public async Task Load_StringColumnWithMissingEnumKey_ReportsSheetAndValue()
    {
        var exception = await LoadAndCatchAsync(HeroesCsv, QuestsCsv, RewardsCsv, SkillBooksWithMissingNameCsv);

        var inner = Assert.Single(exception.InnerExceptions);
        Assert.Equal(
            "'GameItems' Excel 파일의 'SkillBooks' 시트: 'SkillBookRecord.SkillName'의 'Meteor' 값이 'SkillTable.Id'에 없습니다.",
            inner.Message);
    }

    [Fact]
    public async Task Load_StringColumnWithDifferentCaseEnumName_Fails()
    {
        var exception = await LoadAndCatchAsync(HeroesCsv, QuestsCsv, RewardsCsv, SkillBooksWithLowercaseNameCsv);

        var inner = Assert.Single(exception.InnerExceptions);
        Assert.Contains("'heal'", inner.Message, StringComparison.Ordinal);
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
            diagnostic.GetMessage(CultureInfo.GetCultureInfo("ko")));
    }

    private static Task<GameStaticData> LoadAsync(string heroesCsv, string questsCsv, string rewardsCsv)
    {
        return LoadAsync(heroesCsv, questsCsv, rewardsCsv, SkillBooksCsv);
    }

    private static async Task<GameStaticData> LoadAsync(
        string heroesCsv,
        string questsCsv,
        string rewardsCsv,
        string skillBooksCsv)
    {
        using var dir = new CsvTestDirectory();
        dir.Write("GameItems.Items.csv", ItemsCsv);
        dir.Write("GameItems.Currencies.csv", CurrenciesCsv);
        dir.Write("GameItems.Heroes.csv", heroesCsv);
        dir.Write("GameItems.Quests.csv", questsCsv);
        dir.Write("GameItems.Rewards.csv", rewardsCsv);
        dir.Write("GameItems.Skills.csv", SkillsCsv);
        dir.Write("GameItems.SkillBooks.csv", skillBooksCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);

        return staticData;
    }

    private static Task<AggregateException> LoadAndCatchAsync(string heroesCsv, string questsCsv, string rewardsCsv)
    {
        return LoadAndCatchAsync(heroesCsv, questsCsv, rewardsCsv, SkillBooksCsv);
    }

    private static async Task<AggregateException> LoadAndCatchAsync(
        string heroesCsv,
        string questsCsv,
        string rewardsCsv,
        string skillBooksCsv)
    {
        using var korean = new KoreanUiCulture();

        return await Assert.ThrowsAsync<AggregateException>(
            () => LoadAsync(heroesCsv, questsCsv, rewardsCsv, skillBooksCsv));
    }
}
