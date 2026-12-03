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

// 로드 쪽에서 원소마다 패턴을 보는 테스트는 CsvMappingBehaviorTests/CollectionElementValidationMappingTests 다.
public partial class CollectionElementPatternTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("[SingleColumnCollection(\",\")] ImmutableArray<string> Parameter", "alpha,beta")]
    [InlineData("[SingleColumnCollection(\",\")] FrozenSet<string> Parameter", "alpha,beta")]
    [InlineData("[SingleColumnCollection(\",\")] [NullString(\"~\")] ImmutableArray<string?> Parameter", "alpha,~,beta")]
    [InlineData("[SingleColumnCollection(\",\")] [NullString(\"~\")] FrozenSet<string?> Parameter", "alpha,~,beta")]
    [InlineData("[Length(2)] ImmutableArray<string> Parameter", "alpha", "beta")]
    [InlineData("[Length(2)] FrozenSet<string> Parameter", "alpha", "beta")]
    [InlineData("[Length(2)] [NullString(\"~\")] ImmutableArray<string?> Parameter", "alpha", "~")]
    [InlineData("[Length(2)] [NullString(\"~\")] FrozenSet<string?> Parameter", "alpha", "~")]
    public void ElementsMatchingPattern_AreAccepted(string parameterDeclaration, params string[] cellValues)
    {
        var logger = CreateLogger();
        var setup = CreateContext(parameterDeclaration, cellValues, logger);

        setup.ParameterSchema.CheckCompatibility(setup.Context);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[SingleColumnCollection(\",\")] ImmutableArray<string> Parameter", "Value 'Beta' in cell A1 ('Parameter') must match pattern '^[a-z]+$'.", "alpha,Beta")]
    [InlineData("[SingleColumnCollection(\",\")] FrozenSet<string> Parameter", "Value 'Beta' in cell A1 ('Parameter') must match pattern '^[a-z]+$'.", "alpha,Beta")]
    [InlineData("[SingleColumnCollection(\",\")] [NullString(\"~\")] ImmutableArray<string?> Parameter", "Value 'Beta' in cell A1 ('Parameter') must match pattern '^[a-z]+$'.", "~,Beta")]
    [InlineData("[SingleColumnCollection(\",\")] [NullString(\"~\")] FrozenSet<string?> Parameter", "Value 'Beta' in cell A1 ('Parameter') must match pattern '^[a-z]+$'.", "~,Beta")]
    [InlineData("[Length(2)] ImmutableArray<string> Parameter", "Value 'Beta' in cell A2 ('Parameter') must match pattern '^[a-z]+$'.", "alpha", "Beta")]
    [InlineData("[Length(2)] FrozenSet<string> Parameter", "Value 'Beta' in cell A2 ('Parameter') must match pattern '^[a-z]+$'.", "alpha", "Beta")]
    [InlineData("[Length(2)] [NullString(\"~\")] ImmutableArray<string?> Parameter", "Value 'Beta' in cell A2 ('Parameter') must match pattern '^[a-z]+$'.", "~", "Beta")]
    [InlineData("[Length(2)] [NullString(\"~\")] FrozenSet<string?> Parameter", "Value 'Beta' in cell A2 ('Parameter') must match pattern '^[a-z]+$'.", "~", "Beta")]
    public void ElementNotMatchingPattern_IsRejectedNamingTheElement(string parameterDeclaration, string expected, params string[] cellValues)
    {
        var logger = CreateLogger();
        var setup = CreateContext(parameterDeclaration, cellValues, logger);

        var exception = Assert.Throws<InvalidOperationException>(() => setup.ParameterSchema.CheckCompatibility(setup.Context));
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    private sealed record CompatibilitySetup(ParameterSchemaBase ParameterSchema, CompatibilityContext Context);

    private static CompatibilitySetup CreateContext(string parameterDeclaration, string[] cellValues, ILogger logger)
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        [RegularExpression("^[a-z]+$")] {parameterDeclaration},
                    );
                    """;

        var loadResult = RecordSchemaLoader.OnLoad(code, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResult, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);
        var catalogs = new MetadataCatalogs(recordSchemaCatalog);

        var cells = cellValues
            .Select((value, index) => new CellData($"A{index + 1}", value, "Parameter"))
            .ToArray();
        var context = CompatibilityContext.CreateCollectKey(catalogs, cells);
        var parameterSchema = Assert.Single(recordSchemaCatalog.StaticDataRecordSchemata[0].ParameterSchemata);

        return new CompatibilitySetup(parameterSchema, context);
    }

    private TestOutputLogger<CollectionElementPatternTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var logger = factory.CreateLogger<CollectionElementPatternTests>() as TestOutputLogger<CollectionElementPatternTests>;
        if (logger is null)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
