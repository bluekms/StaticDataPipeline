using System.Globalization;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests.RecordTypes;

public class NullableParameterKeyTests(ITestOutputHelper testOutputHelper)
{
    // language=C#
    private const string RecordSetSource = """
        [StaticDataRecord("Shop", "Bundles")]
        public sealed partial record BundleRecord(
            [Length(2)] FrozenSet<BundleItem> Items
        );

        public sealed record BundleItem(int ItemId, [NullString("-")] int? Bonus);
        """;

    // language=C#
    private const string RecordMapSource = """
        [StaticDataRecord("Shop", "Rewards")]
        public sealed partial record RewardRecord(
            [Length(2)] FrozenDictionary<int, Reward> Rewards
        );

        public sealed record Reward([Key] int Grade, [NullString("-")] int? Bonus);
        """;

    // language=C#
    private const string NullableOnlyParameterSource = """
        [StaticDataRecord("Shop", "Tags")]
        public sealed partial record TagRecord(
            [Length(2)] [NullString("-")] FrozenSet<Tag?> Tags
        );

        public sealed record Tag(string Label);
        """;

    [Fact]
    public void RecordSet_NullParameterInElementsWithDifferentValues_IsNotDuplicate()
    {
        var logger = CreateLogger();

        Check(RecordSetSource, ["100", "-", "200", "-"], logger);

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RecordSet_SameElementsWithNullParameter_IsDuplicate()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<InvalidOperationException>(() => Check(RecordSetSource, ["100", "-", "100", "-"], logger));

        Assert.StartsWith(DuplicatePrefix(), ex.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RecordMap_NonKeyParameterNullInTwoValues_IsNotDuplicate()
    {
        var logger = CreateLogger();

        Check(RecordMapSource, ["1", "-", "2", "-"], logger);

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RecordSet_OnlyParameterNull_IsNullKey()
    {
        var logger = CreateLogger();

        Check(NullableOnlyParameterSource, ["-", "x"], logger);

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RecordSet_OnlyParameterNullInTwoElements_IsDuplicate()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<InvalidOperationException>(() => Check(NullableOnlyParameterSource, ["-", "-"], logger));

        Assert.StartsWith(DuplicatePrefix(), ex.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RecordMap_SameKeyInTwoElements_NamesOnlyKeyCellsAndCellText()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<InvalidOperationException>(() => Check(RecordMapSource, ["1", "10", "1", "20"], logger));

        var expected = string.Format(CultureInfo.CurrentCulture, Messages.Composite.DuplicateValuesInArgument, "A1, A3", "'1'");
        Assert.Equal(expected, ex.Message);
    }

    [Fact]
    public void RecordSet_SameElements_NamesEveryCellOfTheElements()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<InvalidOperationException>(() => Check(RecordSetSource, ["100", "-", "100", "-"], logger));

        var expected = string.Format(CultureInfo.CurrentCulture, Messages.Composite.DuplicateValuesInArgument, "A1, A2, A3, A4", "'100, -'");
        Assert.Equal(expected, ex.Message);
    }

    private static string DuplicatePrefix()
    {
        var format = Messages.DuplicateValuesInArgument;

        return format[..format.IndexOf('{', StringComparison.Ordinal)];
    }

    private static void Check(string code, string[] values, ILogger logger)
    {
        var catalogs = CreateCatalogs(code, logger);
        var cells = values
            .Select((value, i) => new CellData(FormattableString.Invariant($"A{i + 1}"), value))
            .ToList();
        var context = CompatibilityContext.CreateCollectKey(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                parameterSchema.CheckCompatibility(context);
            }
        }
    }

    private static MetadataCatalogs CreateCatalogs(string code, ILogger logger)
    {
        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);

        return new(recordSchemaCatalog);
    }

    private TestOutputLogger<NullableParameterKeyTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<NullableParameterKeyTests>() is not TestOutputLogger<NullableParameterKeyTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
