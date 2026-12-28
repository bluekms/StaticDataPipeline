using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ForeignKeyTests;

public partial class ForeignKeyPrimitiveColumnToEnumKeyTests(ITestOutputHelper testOutputHelper)
{
    private TestOutputLogger<ForeignKeyPrimitiveColumnToEnumKeyTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ForeignKeyPrimitiveColumnToEnumKeyTests>()
            is not TestOutputLogger<ForeignKeyPrimitiveColumnToEnumKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }

    private enum RewardKind
    {
        Item,
        Currency,
        Equip,
    }

    private enum CurrencyKind
    {
        Gold = 1,
        Coin = Gold,
        Gem = 2,
    }

    private enum EquipSlot
    {
        Weapon = 1,
        Armor = 2,
    }

    [StaticDataRecord("Item", "Sheet1")]
    private sealed partial record ItemRecord([Key] int Id, string Name);

    [StaticDataRecord("Currency", "Sheet1")]
    private sealed partial record CurrencyRecord(
        [Key] CurrencyKind Id,
        string Name,
        [NullString("")] CurrencyKind? Substitute);

    [StaticDataRecord("Equip", "Sheet1")]
    private sealed partial record EquipRecord(
        [Key] EquipRecord.EquipId Id,
        string Name,
        [NullString("")] EquipRecord.EquipId? Backup)
    {
        public readonly record struct EquipId(EquipSlot Value);
    }

    [StaticDataRecord("Price", "Sheet1")]
    private sealed partial record PriceRecord(
        int Id,
        [ForeignKey("Currency", "Id")] int CurrencyId,
        [NullString("")] [ForeignKey("Currency", "Substitute")] int? SubstituteId,
        [NullString("")] [ForeignKey("Equip", "Backup")] int? BackupEquipId);

    [StaticDataRecord("Reward", "Sheet1")]
    private sealed partial record RewardRecord(
        int Id,
        RewardKind Kind,
        [SwitchForeignKey(nameof(Kind), "Item", "Item", "Id")]
        [SwitchForeignKey(nameof(Kind), "Currency", "Currency", "Id")]
        [SwitchForeignKey(nameof(Kind), "Equip", "Equip", "Id")]
        int TargetId);

    [StaticDataRecord("Bundle", "Sheet1")]
    private sealed partial record BundleRecord(
        int Id,
        [Length(2)] [ForeignKey("Currency", "Id")] ImmutableArray<int> CurrencyIds,
        [NullString("")] [ForeignKey("Currency", "Id")] int? BonusCurrencyId);

    [StaticDataRecord("Label", "Sheet1")]
    private sealed partial record LabelRecord(
        int Id,
        [ForeignKey("Currency", "Id")] string CurrencyName,
        [NullString("")] [ForeignKey("Currency", "Substitute")] string? SubstituteName,
        [NullString("")] [ForeignKey("Equip", "Id")] string? EquipName);

    [StaticDataRecord("NamedReward", "Sheet1")]
    private sealed partial record NamedRewardRecord(
        int Id,
        RewardKind Kind,
        [SwitchForeignKey(nameof(Kind), "Item", "Item", "Name")]
        [SwitchForeignKey(nameof(Kind), "Currency", "Currency", "Id")]
        [SwitchForeignKey(nameof(Kind), "Equip", "Equip", "Id")]
        string TargetName);

    private partial class ItemTable(ImmutableArray<ItemRecord> records)
        : StaticDataTable<ItemRecord>(records);

    private partial class CurrencyTable(ImmutableArray<CurrencyRecord> records)
        : StaticDataTable<CurrencyRecord>(records);

    private partial class EquipTable(ImmutableArray<EquipRecord> records)
        : StaticDataTable<EquipRecord>(records);

    private partial class PriceTable(ImmutableArray<PriceRecord> records)
        : StaticDataTable<PriceRecord>(records);

    private partial class RewardTable(ImmutableArray<RewardRecord> records)
        : StaticDataTable<RewardRecord>(records);

    private partial class BundleTable(ImmutableArray<BundleRecord> records)
        : StaticDataTable<BundleRecord>(records);

    private partial class LabelTable(ImmutableArray<LabelRecord> records)
        : StaticDataTable<LabelRecord>(records);

    private partial class NamedRewardTable(ImmutableArray<NamedRewardRecord> records)
        : StaticDataTable<NamedRewardRecord>(records);

    private partial class PrimitiveToEnumStaticData(ILogger logger)
        : StaticDataManager<PrimitiveToEnumStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            ItemTable Item,
            CurrencyTable Currency,
            EquipTable Equip,
            PriceTable Price,
            RewardTable Reward,
            BundleTable Bundle,
            LabelTable Label,
            NamedRewardTable NamedReward);
    }

    private const string ItemCsv =
        """
        Id,Name
        10001,Sword
        10002,Shield
        """;

    private const string CurrencyCsv =
        """
        Id,Name,Substitute
        Gold,Coin,Gem
        Gem,Jewel,
        99,Token,
        """;

    // enum 키가 받는 표기를 모두 쓴다: 이름(Gold), 값이 같은 다른 이름(Coin), 멤버의 숫자(2), 멤버에 없는 숫자 키(99, 099, 7).
    // SubstituteName 은 키가 아닌 컬럼을 가리켜 이름만 쓴다.
    private const string ValidLabelCsv =
        """
        Id,CurrencyName,SubstituteName,EquipName
        1,Gold,Gem,Weapon
        2,Coin,Gem,Armor
        3,99,,2
        4,099,,7
        """;

    // Item 갈래의 타겟은 string 컬럼이라 글자 그대로 찾고, 나머지 갈래의 타겟은 enum 키라 enum 값으로 바꿔 찾는다.
    private const string ValidNamedRewardCsv =
        """
        Id,Kind,TargetName
        1,Currency,Gem
        2,Equip,Armor
        3,Item,Sword
        """;

    private const string EquipCsv =
        """
        Id,Name,Backup
        Weapon,Blade,
        Armor,Plate,Weapon
        7,Relic,
        """;

    private const string ValidPriceCsv =
        """
        Id,CurrencyId,SubstituteId,BackupEquipId
        1,1,2,1
        2,2,,
        """;

    private const string MissingPriceCsv =
        """
        Id,CurrencyId,SubstituteId,BackupEquipId
        1,1,,
        2,3,,
        """;

    private const string MissingSubstitutePriceCsv =
        """
        Id,CurrencyId,SubstituteId,BackupEquipId
        1,1,1,
        """;

    private const string MissingBackupEquipPriceCsv =
        """
        Id,CurrencyId,SubstituteId,BackupEquipId
        1,1,,2
        """;

    private const string ValidRewardCsv =
        """
        Id,Kind,TargetId
        1,Item,10001
        2,Currency,2
        3,Equip,1
        """;

    private const string OtherBranchRewardCsv =
        """
        Id,Kind,TargetId
        1,Currency,10001
        """;

    private const string MissingEquipRewardCsv =
        """
        Id,Kind,TargetId
        1,Equip,9
        """;

    private const string ValidBundleCsv =
        """
        Id,CurrencyIds[0],CurrencyIds[1],BonusCurrencyId
        1,1,2,
        2,2,1,1
        """;

    private const string MissingElementBundleCsv =
        """
        Id,CurrencyIds[0],CurrencyIds[1],BonusCurrencyId
        1,1,5,
        """;

    private const string MissingNullableBundleCsv =
        """
        Id,CurrencyIds[0],CurrencyIds[1],BonusCurrencyId
        1,1,2,7
        """;

    private static CsvTestDirectory CreateDirectory(string priceCsv, string rewardCsv, string bundleCsv)
    {
        return CreateDirectory(priceCsv, rewardCsv, bundleCsv, ValidLabelCsv, ValidNamedRewardCsv);
    }

    private static CsvTestDirectory CreateStringColumnDirectory(string labelCsv, string namedRewardCsv)
    {
        return CreateDirectory(ValidPriceCsv, ValidRewardCsv, ValidBundleCsv, labelCsv, namedRewardCsv);
    }

    private static CsvTestDirectory CreateDirectory(
        string priceCsv,
        string rewardCsv,
        string bundleCsv,
        string labelCsv,
        string namedRewardCsv)
    {
        var dir = new CsvTestDirectory();
        dir.Write("Item.Sheet1.csv", ItemCsv);
        dir.Write("Currency.Sheet1.csv", CurrencyCsv);
        dir.Write("Equip.Sheet1.csv", EquipCsv);
        dir.Write("Price.Sheet1.csv", priceCsv);
        dir.Write("Reward.Sheet1.csv", rewardCsv);
        dir.Write("Bundle.Sheet1.csv", bundleCsv);
        dir.Write("Label.Sheet1.csv", labelCsv);
        dir.Write("NamedReward.Sheet1.csv", namedRewardCsv);

        return dir;
    }

    [Fact]
    public async Task Load_PrimitiveColumnsPointingAtEnumKeys_Succeeds()
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(ValidPriceCsv, ValidRewardCsv, ValidBundleCsv);

        var staticData = new PrimitiveToEnumStaticData(logger);
        await staticData.LoadAsync(dir.Path);

        Assert.Equal(2, staticData.Current.Price.Records.Length);
        Assert.Equal(3, staticData.Current.Reward.Records.Length);
        Assert.Equal(2, staticData.Current.Bundle.Records.Length);
        Assert.Equal(4, staticData.Current.Label.Records.Length);
        Assert.Equal(3, staticData.Current.NamedReward.Records.Length);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData(MissingPriceCsv, ValidRewardCsv, ValidBundleCsv, "CurrencyId", "3")]
    [InlineData(MissingSubstitutePriceCsv, ValidRewardCsv, ValidBundleCsv, "SubstituteId", "1")]
    [InlineData(MissingBackupEquipPriceCsv, ValidRewardCsv, ValidBundleCsv, "BackupEquipId", "2")]
    [InlineData(ValidPriceCsv, OtherBranchRewardCsv, ValidBundleCsv, "TargetId", "10001")]
    [InlineData(ValidPriceCsv, MissingEquipRewardCsv, ValidBundleCsv, "TargetId", "9")]
    [InlineData(ValidPriceCsv, ValidRewardCsv, MissingElementBundleCsv, "CurrencyIds[1]", "5")]
    [InlineData(ValidPriceCsv, ValidRewardCsv, MissingNullableBundleCsv, "BonusCurrencyId", "7")]
    public async Task Load_PrimitiveColumnValueMissingFromEnumKeys_ThrowsAggregateException(
        string priceCsv,
        string rewardCsv,
        string bundleCsv,
        string expectedColumn,
        string expectedValue)
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(priceCsv, rewardCsv, bundleCsv);

        var staticData = new PrimitiveToEnumStaticData(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Contains(expectedColumn, inner.Message, StringComparison.Ordinal);
        Assert.Contains("'" + expectedValue + "'", inner.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }

    // 멤버에 없는 이름, 키에 없는 숫자, 대소문자가 다른 이름, 다른 테이블의 이름은 받지 않는다.
    // 키가 아닌 컬럼을 가리키면 그 컬럼에 있는 멤버의 숫자(2 는 Gem)도 받지 않는다.
    [Theory]
    [InlineData("Id,CurrencyName,SubstituteName,EquipName\n1,Gold,2,", ValidNamedRewardCsv, "SubstituteName", "2")]
    [InlineData("Id,CurrencyName,SubstituteName,EquipName\n1,Silver,,", ValidNamedRewardCsv, "CurrencyName", "Silver")]
    [InlineData("Id,CurrencyName,SubstituteName,EquipName\n1,3,,", ValidNamedRewardCsv, "CurrencyName", "3")]
    [InlineData("Id,CurrencyName,SubstituteName,EquipName\n1,gold,,", ValidNamedRewardCsv, "CurrencyName", "gold")]
    [InlineData("Id,CurrencyName,SubstituteName,EquipName\n1,Gold,Gold,", ValidNamedRewardCsv, "SubstituteName", "Gold")]
    [InlineData("Id,CurrencyName,SubstituteName,EquipName\n1,Gold,,Gold", ValidNamedRewardCsv, "EquipName", "Gold")]
    [InlineData(ValidLabelCsv, "Id,Kind,TargetName\n1,Currency,Weapon", "TargetName", "Weapon")]
    [InlineData(ValidLabelCsv, "Id,Kind,TargetName\n1,Item,Gem", "TargetName", "Gem")]
    public async Task Load_StringColumnValueMissingFromEnumKeys_ThrowsAggregateException(
        string labelCsv,
        string namedRewardCsv,
        string expectedColumn,
        string expectedValue)
    {
        var logger = CreateLogger();

        using var dir = CreateStringColumnDirectory(labelCsv, namedRewardCsv);

        var staticData = new PrimitiveToEnumStaticData(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Contains(expectedColumn, inner.Message, StringComparison.Ordinal);
        Assert.Contains("'" + expectedValue + "'", inner.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }
}
