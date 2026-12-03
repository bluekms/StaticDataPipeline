using System.Globalization;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests.CollectionParameterSchemaTests;

// 같은 선언과 셀을 로드 쪽에서 보는 테스트는 CsvMappingBehaviorTests/SingleColumnEmptyElementMappingTests 다.
public partial class SingleColumnEmptyElementTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("ImmutableArray<string> Parameter", "A,,B")]
    [InlineData("ImmutableArray<string> Parameter", "A, ,B")]
    [InlineData("ImmutableArray<string> Parameter", ",A")]
    [InlineData("ImmutableArray<string> Parameter", "A,")]
    [InlineData("ImmutableArray<string> Parameter", ",")]
    [InlineData("FrozenSet<string> Parameter", "A,,B")]
    [InlineData("[NullString(\"\")] ImmutableArray<string?> Parameter", "A,,B")]
    [InlineData("[NullString(\"-\")] FrozenSet<string?> Parameter", "A,,-")]
    [InlineData("[CountRange(3, 3)] ImmutableArray<string> Parameter", "A,,B")]
    public void EmptyStringElement_IsAccepted(string parameterDeclaration, string cellValue)
    {
        var logger = CreateLogger();
        var setup = CreateContext(parameterDeclaration, cellValue, logger);

        setup.ParameterSchema.CheckCompatibility(setup.Context);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<int> Parameter", "1,,2", "Value '' in cell A1 ('Parameter') cannot be read as int.")]
    [InlineData("ImmutableArray<int> Parameter", "1, ,2", "Value '' in cell A1 ('Parameter') cannot be read as int.")]
    [InlineData("FrozenSet<int> Parameter", "1,,2", "Value '' in cell A1 ('Parameter') cannot be read as int.")]
    [InlineData("FrozenSet<string> Parameter", "A,,,B", "Duplicate values in cell(s) A1")]
    [InlineData("[NullString(\"\")] FrozenSet<string?> Parameter", "A,,,B", "Duplicate values in cell(s) A1")]
    [InlineData("[CountRange(1, 2)] ImmutableArray<string> Parameter", "A,,B", "contains 3 element(s)")]
    [InlineData("[RegularExpression(\".+\")] ImmutableArray<string> Parameter", "A,,B", "Value '' in cell A1 ('Parameter') must match pattern '.+'.")]
    [InlineData("[RegularExpression(\".+\")] FrozenSet<string> Parameter", "A,,B", "Value '' in cell A1 ('Parameter') must match pattern '.+'.")]
    public void EmptyElement_IsRejectedByElementTypeOrOtherRule(string parameterDeclaration, string cellValue, string expected)
    {
        var logger = CreateLogger();
        var setup = CreateContext(parameterDeclaration, cellValue, logger);

        var exception = Assert.ThrowsAny<Exception>(() => setup.ParameterSchema.CheckCompatibility(setup.Context));
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    private sealed record CompatibilitySetup(ParameterSchemaBase ParameterSchema, CompatibilityContext Context);

    private static CompatibilitySetup CreateContext(string parameterDeclaration, string cellValue, ILogger logger)
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        [SingleColumnCollection(",")] {parameterDeclaration},
                    );
                    """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        var catalogs = new MetadataCatalogs(recordSchemaCatalog);

        var cells = new[] { new CellData("A1", cellValue, "Parameter") };
        var context = CompatibilityContext.CreateCollectKey(catalogs, cells);
        var parameterSchema = Assert.Single(recordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata);

        return new CompatibilitySetup(parameterSchema, context);
    }

    private TestOutputLogger<SingleColumnEmptyElementTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var logger = factory.CreateLogger<SingleColumnEmptyElementTests>() as TestOutputLogger<SingleColumnEmptyElementTests>;
        if (logger is null)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
