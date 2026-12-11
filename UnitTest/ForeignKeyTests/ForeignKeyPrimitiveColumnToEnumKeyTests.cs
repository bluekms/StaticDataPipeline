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
        Gem = 2,
    }

    private enum EquipSlot
    {
        Weapon = 1,
        Armor = 2,
    }

    [StaticDataRecord("Item", "Sheet1")]
    private partial record ItemRecord([Key] int Id, string Name);

    [StaticDataRecord("Currency", "Sheet1")]
    private partial record CurrencyRecord(
        [Key] CurrencyKind Id,
        string Name,
        [NullString("")] CurrencyKind? Substitute);

    [StaticDataRecord("Equip", "Sheet1")]
    private partial record EquipRecord(
        [Key] EquipRecord.EquipId Id,
        string Name,
        [NullString("")] EquipRecord.EquipId? Backup)
    {
        public readonly record struct EquipId(EquipSlot Value);
    }

    [StaticDataRecord("Price", "Sheet1")]
    private partial record PriceRecord(
        int Id,
        [ForeignKey("Currency", "Id")] int CurrencyId,
        [NullString("")] [ForeignKey("Currency", "Substitute")] int? SubstituteId,
        [NullString("")] [ForeignKey("Equip", "Backup")] int? BackupEquipId);

    [StaticDataRecord("Reward", "Sheet1")]
    private partial record RewardRecord(
        int Id,
        RewardKind Kind,
        [SwitchForeignKey(nameof(Kind), "Item", "Item", "Id")]
        [SwitchForeignKey(nameof(Kind), "Currency", "Currency", "Id")]
        [SwitchForeignKey(nameof(Kind), "Equip", "Equip", "Id")]
        int TargetId);

    [StaticDataRecord("Bundle", "Sheet1")]
    private partial record BundleRecord(
        int Id,
        [Length(2)] [ForeignKey("Currency", "Id")] ImmutableArray<int> CurrencyIds,
        [NullString("")] [ForeignKey("Currency", "Id")] int? BonusCurrencyId);

    private sealed partial class ItemTable(ImmutableArray<ItemRecord> records)
        : StaticDataTable<ItemRecord>(records);

    private sealed partial class CurrencyTable(ImmutableArray<CurrencyRecord> records)
        : StaticDataTable<CurrencyRecord>(records);

    private sealed partial class EquipTable(ImmutableArray<EquipRecord> records)
        : StaticDataTable<EquipRecord>(records);

    private sealed partial class PriceTable(ImmutableArray<PriceRecord> records)
        : StaticDataTable<PriceRecord>(records);

    private sealed partial class RewardTable(ImmutableArray<RewardRecord> records)
        : StaticDataTable<RewardRecord>(records);

    private sealed partial class BundleTable(ImmutableArray<BundleRecord> records)
        : StaticDataTable<BundleRecord>(records);

    private sealed partial class PrimitiveToEnumStaticData(ILogger logger)
        : StaticDataManager<PrimitiveToEnumStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            ItemTable Item,
            CurrencyTable Currency,
            EquipTable Equip,
            PriceTable Price,
            RewardTable Reward,
            BundleTable Bundle);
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
        """;

    private const string EquipCsv =
        """
        Id,Name,Backup
        Weapon,Blade,
        Armor,Plate,Weapon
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
        var dir = new CsvTestDirectory();
        dir.Write("Item.Sheet1.csv", ItemCsv);
        dir.Write("Currency.Sheet1.csv", CurrencyCsv);
        dir.Write("Equip.Sheet1.csv", EquipCsv);
        dir.Write("Price.Sheet1.csv", priceCsv);
        dir.Write("Reward.Sheet1.csv", rewardCsv);
        dir.Write("Bundle.Sheet1.csv", bundleCsv);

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
        Assert.Empty(logger.Logs);
    }
}
