using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests.CollectionParameterSchemaTests;

public partial class SingleColumnTrimTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("[SingleColumnCollection(\",\")] ImmutableArray<Category> Parameter", "Weapon, Armor")]
    [InlineData("[SingleColumnCollection(\",\")] ImmutableArray<int> Parameter", " 1 , 2 ")]
    [InlineData("[SingleColumnCollection(\",\")] FrozenSet<int> Parameter", "1, 2")]
    [InlineData("[SingleColumnCollection(\",\")] [NullString(\"NULL\")] ImmutableArray<int?> Parameter", "1, NULL ,3")]
    [InlineData("[SingleColumnCollection(\",\")] [NullString(\"NULL\")] FrozenSet<int?> Parameter", " 1 ,NULL")]
    public void SurroundingSpaces_AreIgnored(string parameterDeclaration, string cellValue)
    {
        var logger = CreateLogger();
        var setup = CreateContext(parameterDeclaration, cellValue, logger);

        setup.ParameterSchema.CheckCompatibility(setup.Context);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[SingleColumnCollection(\",\")] ImmutableArray<int> Parameter", "1, ,2")]
    [InlineData("[SingleColumnCollection(\",\")] ImmutableArray<int> Parameter", "1,,2")]
    public void BlankPiece_IsRejected(string parameterDeclaration, string cellValue)
    {
        var logger = CreateLogger();
        var setup = CreateContext(parameterDeclaration, cellValue, logger);

        Assert.Throws<InvalidOperationException>(() => setup.ParameterSchema.CheckCompatibility(setup.Context));
        Assert.Empty(logger.Logs);
    }

    private sealed record CompatibilitySetup(ParameterSchemaBase ParameterSchema, CompatibilityContext Context);

    private static CompatibilitySetup CreateContext(string parameterDeclaration, string cellValue, ILogger logger)
    {
        // language=C#
        var code = $$"""
                    public enum Category
                    {
                        Weapon,
                        Armor,
                    }

                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        {{parameterDeclaration}},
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

    private TestOutputLogger<SingleColumnTrimTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<SingleColumnTrimTests>() is not TestOutputLogger<SingleColumnTrimTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
