using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests.CollectionParameterSchemaTests;

public partial class SingleColumnEmptyCellTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("ImmutableArray<int>")]
    [InlineData("FrozenSet<int>")]
    public void EmptyCell_WithZeroLowerBound_IsAccepted(string collectionType)
    {
        var logger = CreateLogger();
        var context = CreateContext($"[SingleColumnCollection(\",\")] [CountRange(0, 3)] {collectionType} Parameter", string.Empty, logger);

        context.ParameterSchema.CheckCompatibility(context.Context);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<int>")]
    [InlineData("FrozenSet<int>")]
    public void EmptyCell_WithoutCountRange_IsAccepted(string collectionType)
    {
        var logger = CreateLogger();
        var context = CreateContext($"[SingleColumnCollection(\",\")] {collectionType} Parameter", string.Empty, logger);

        context.ParameterSchema.CheckCompatibility(context.Context);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<int>")]
    [InlineData("FrozenSet<int>")]
    public void WhitespaceOnlyCell_IsEmptyCollection(string collectionType)
    {
        var logger = CreateLogger();
        var context = CreateContext($"[SingleColumnCollection(\",\")] [CountRange(0, 3)] {collectionType} Parameter", "  ", logger);

        context.ParameterSchema.CheckCompatibility(context.Context);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<int>")]
    [InlineData("FrozenSet<int>")]
    public void EmptyCell_WithPositiveLowerBound_IsRejected(string collectionType)
    {
        var logger = CreateLogger();
        var context = CreateContext($"[SingleColumnCollection(\",\")] [CountRange(1, 3)] {collectionType} Parameter", string.Empty, logger);

        Assert.Throws<ArgumentOutOfRangeException>(() => context.ParameterSchema.CheckCompatibility(context.Context));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void EmptyCell_NullableElementWithEmptyNullString_IsOneNullElement()
    {
        var logger = CreateLogger();
        var context = CreateContext("[SingleColumnCollection(\",\")] [NullString(\"\")] [CountRange(1, 3)] ImmutableArray<int?> Parameter", string.Empty, logger);

        context.ParameterSchema.CheckCompatibility(context.Context);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void EmptyCell_NullableElementWithNonEmptyNullString_IsEmptyCollection()
    {
        var logger = CreateLogger();
        var context = CreateContext("[SingleColumnCollection(\",\")] [NullString(\"NULL\")] [CountRange(1, 3)] ImmutableArray<int?> Parameter", string.Empty, logger);

        Assert.Throws<ArgumentOutOfRangeException>(() => context.ParameterSchema.CheckCompatibility(context.Context));
        Assert.Empty(logger.Logs);
    }

    private sealed record CompatibilitySetup(ParameterSchemaBase ParameterSchema, CompatibilityContext Context);

    private static CompatibilitySetup CreateContext(string parameterDeclaration, string cellValue, ILogger logger)
    {
        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        {parameterDeclaration},
                    );
                    """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        var catalogs = new MetadataCatalogs(recordSchemaCatalog);

        var cells = new[] { new CellData("A1", cellValue) };
        var context = CompatibilityContext.CreateCollectKey(catalogs, cells);
        var parameterSchema = Assert.Single(recordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata);

        return new CompatibilitySetup(parameterSchema, context);
    }

    private TestOutputLogger<SingleColumnEmptyCellTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<SingleColumnEmptyCellTests>() is not TestOutputLogger<SingleColumnEmptyCellTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
