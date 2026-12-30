using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests.CollectionParameterSchemaTests;

public partial class SingleColumnBrandingElementTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("ImmutableArray<ItemId>", "10001, 10002,10003")]
    [InlineData("FrozenSet<ItemId>", "10001, 10002,10003")]
    [InlineData("ImmutableArray<ItemId>", "10001,10001")]
    [InlineData("ImmutableArray<ItemId>", "")]
    [InlineData("[NullString(\"-\")] ImmutableArray<ItemId?>", "10001,-,-")]
    [InlineData("[NullString(\"-\")] FrozenSet<ItemId?>", "10001,-")]
    public void Parts_AreCheckedInOneCell(string collectionType, string cellValue)
    {
        var logger = CreateLogger();
        var setup = CreateContext($"[SingleColumnCollection(\",\")] {collectionType} ItemIds", cellValue, logger);

        setup.Schemata[0].CheckCompatibility(setup.Context);
        Assert.Equal(1, setup.Context.Position);

        setup.Schemata[1].CheckCompatibility(setup.Context);
        Assert.Equal(2, setup.Context.Position);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<ItemId>", "10001,x")]
    [InlineData("ImmutableArray<ItemId>", "10001,0")]
    [InlineData("FrozenSet<ItemId>", "10001,10001")]
    [InlineData("[NullString(\"-\")] FrozenSet<ItemId?>", "-,-")]
    [InlineData("[Length(2)] ImmutableArray<ItemId>", "10001")]
    public void InvalidParts_AreRejected(string collectionType, string cellValue)
    {
        var logger = CreateLogger();
        var setup = CreateContext($"[SingleColumnCollection(\",\")] {collectionType} ItemIds", cellValue, logger);

        Assert.ThrowsAny<Exception>(() => setup.Schemata[0].CheckCompatibility(setup.Context));
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("FrozenSet<ItemId>", "ItemIds")]
    [InlineData("FrozenSet<ItemId>", "Value")]
    [InlineData("[NullString(\"-\")] FrozenSet<ItemId?>", "Value")]
    [InlineData("ImmutableArray<ItemId>", "Value")]
    public void InvalidParts_AreCollectedAndNextColumnIsChecked(string collectionType, string columnName)
    {
        var logger = CreateLogger();
        var errors = new List<Exception>();
        var setup = CreateContext($"[SingleColumnCollection(\",\")] {collectionType} {columnName}", "x,10001,y", logger, errors, columnName);

        setup.Schemata[0].CheckCompatibilityOrCollect(setup.Context);
        Assert.Equal(1, setup.Context.Position);
        Assert.Equal(2, errors.Count);
        Assert.Contains("'x'", errors[0].Message, StringComparison.Ordinal);
        Assert.Contains("'y'", errors[1].Message, StringComparison.Ordinal);

        setup.Schemata[1].CheckCompatibilityOrCollect(setup.Context);
        Assert.Equal(2, setup.Context.Position);
        Assert.Equal(2, errors.Count);
        Assert.Empty(logger.Logs);
    }

    private sealed record CompatibilitySetup(IReadOnlyList<ParameterSchemaBase> Schemata, CompatibilityContext Context);

    private static CompatibilitySetup CreateContext(
        string parameterDeclaration,
        string cellValue,
        ILogger logger,
        List<Exception>? errors = null,
        string columnName = "ItemIds")
    {
        // language=C#
        var code = $"""
                    public readonly record struct ItemId([Range(1, 99999)] int Value);

                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        {parameterDeclaration},
                        string Name
                    );
                    """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        var catalogs = new MetadataCatalogs(recordSchemaCatalog);

        var cells = new[] { new CellData("A1", cellValue, columnName), new CellData("B1", "Potion", "Name") };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells, errors: errors);

        return new CompatibilitySetup(recordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata, context);
    }

    private TestOutputLogger<SingleColumnBrandingElementTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var createdLogger = factory.CreateLogger<SingleColumnBrandingElementTests>();
        if (createdLogger is not TestOutputLogger<SingleColumnBrandingElementTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했다.");
        }

        return logger;
    }
}
