using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests.PrimitiveTypes;

public partial class RangeAttributeDateTimeOffsetTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("2020-01-01 +00:00")]
    [InlineData("2020-06-15 +09:00")]
    [InlineData("2020-12-31 +00:00")]
    public void DateTimeOffsetParameter_WithValueInRange_Succeeds(string value)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeDateTimeOffsetTests>() is not TestOutputLogger<RangeAttributeDateTimeOffsetTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [DateTimeFormat("yyyy-MM-dd zzz")]
                       [Range(typeof(DateTimeOffset), "2020-01-01 +00:00", "2020-12-31 +00:00")]
                       DateTimeOffset Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", value) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                parameterSchema.CheckCompatibility(context);
            }
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("2019-12-31 +00:00")]
    [InlineData("2021-01-01 +00:00")]
    public void DateTimeOffsetParameter_WithValueOutOfRange_ThrowsArgumentOutOfRangeException(string value)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<RangeAttributeDateTimeOffsetTests>() is not TestOutputLogger<RangeAttributeDateTimeOffsetTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        // language=C#
        var code = """
                   [StaticDataRecord("Test", "TestSheet")]
                   public sealed partial record MyRecord(
                       [DateTimeFormat("yyyy-MM-dd zzz")]
                       [Range(typeof(DateTimeOffset), "2020-01-01 +00:00", "2020-12-31 +00:00")]
                       DateTimeOffset Parameter,
                   );
                   """;

        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var cells = new[] { new CellData("A1", value) };
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => parameterSchema.CheckCompatibility(context));
            }
        }

        Assert.Empty(logger.Logs);
    }
}
