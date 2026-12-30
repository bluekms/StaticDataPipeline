using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests.CollectionParameterSchemaTests;

public partial class SingleColumnInSetElementTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("ImmutableArray<int>")]
    [InlineData("FrozenSet<int>")]
    [InlineData("ImmutableArray<ItemId>")]
    [InlineData("FrozenSet<ItemId>")]
    public void DifferentParts_AreDifferentElements(string collectionType)
    {
        var logger = CreateLogger();
        var cells = new[]
        {
            new CellData("A1", "1", "Rewards[0].Count"),
            new CellData("B1", "1,2", "Rewards[0].Ids"),
            new CellData("C1", "1", "Rewards[1].Count"),
            new CellData("D1", "3,4", "Rewards[1].Ids"),
            new CellData("E1", "Potion", "Name"),
        };
        var setup = CreateContext($"int Count, [SingleColumnCollection(\",\")] {collectionType} Ids", cells, logger);

        setup.Schemata[0].CheckCompatibility(setup.Context);
        Assert.Equal(4, setup.Context.Position);

        setup.Schemata[1].CheckCompatibility(setup.Context);
        Assert.Equal(5, setup.Context.Position);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<int>")]
    [InlineData("ImmutableArray<ItemId>")]
    public void ElementWithOnlySingleColumn_IsCompared(string collectionType)
    {
        var logger = CreateLogger();
        var cells = new[]
        {
            new CellData("A1", "1,2", "Rewards[0].Ids"),
            new CellData("B1", "3,4", "Rewards[1].Ids"),
            new CellData("C1", "Potion", "Name"),
        };
        var setup = CreateContext($"[SingleColumnCollection(\",\")] {collectionType} Ids", cells, logger);

        setup.Schemata[0].CheckCompatibility(setup.Context);
        Assert.Equal(2, setup.Context.Position);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<int>", "1,2")]
    [InlineData("ImmutableArray<ItemId>", "1,2")]
    [InlineData("ImmutableArray<ItemId>", "1, 2")]
    public void SameParts_AreDuplicateElements(string collectionType, string secondIds)
    {
        var logger = CreateLogger();
        var cells = new[]
        {
            new CellData("A1", "1", "Rewards[0].Count"),
            new CellData("B1", "1,2", "Rewards[0].Ids"),
            new CellData("C1", "1", "Rewards[1].Count"),
            new CellData("D1", secondIds, "Rewards[1].Ids"),
            new CellData("E1", "Potion", "Name"),
        };
        var setup = CreateContext($"int Count, [SingleColumnCollection(\",\")] {collectionType} Ids", cells, logger);

        Assert.Throws<InvalidOperationException>(() => setup.Schemata[0].CheckCompatibility(setup.Context));
        Assert.Empty(logger.Logs);
    }

    private sealed record CompatibilitySetup(IReadOnlyList<ParameterSchemaBase> Schemata, CompatibilityContext Context);

    private static CompatibilitySetup CreateContext(string rewardParameters, CellData[] cells, ILogger logger)
    {
        // language=C#
        var code = $$"""
                     public readonly record struct ItemId(int Value);

                     public sealed record Reward({{rewardParameters}});

                     [StaticDataRecord("Test", "TestSheet")]
                     public sealed partial record MyRecord(
                         [Length(2)] FrozenSet<Reward> Rewards,
                         string Name
                     );
                     """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        var catalogs = new MetadataCatalogs(recordSchemaCatalog);
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        return new CompatibilitySetup(recordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata, context);
    }

    private TestOutputLogger<SingleColumnInSetElementTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var createdLogger = factory.CreateLogger<SingleColumnInSetElementTests>();
        if (createdLogger is not TestOutputLogger<SingleColumnInSetElementTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했다.");
        }

        return logger;
    }
}
