using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Exceptions;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using SchemaInfoScanner.Schemata.TypedPropertySchemata;
using UnitTest.PropertySchemaCompatibilityTests.PrimitiveTypes;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.PropertySchemaCompatibilityTests;

public class ColumnComparisonExtractionTests(ITestOutputHelper testOutputHelper)
{
    // language=C#
    private const string ScheduleCode = """
        [StaticDataRecord("Test", "TestSheet")]
        public sealed partial record MyRecord(
            [DateTimeFormat("yyyy-MM-dd")] DateTime StartAt,
            [DateTimeFormat("yyyy-MM-dd")] [NullString("")] [GreaterThan(nameof(StartAt))] DateTime? EndAt);
        """;

    // language=C#
    private const string NestedArrayCode = """
        public sealed partial record Span(int From, [GreaterThanOrEqual(nameof(From))] int To);

        [StaticDataRecord("Test", "TestSheet")]
        public sealed partial record MyRecord([Length(2)] ImmutableArray<Span> Spans);
        """;

    [Fact]
    public void RowSatisfyingComparison_Passes()
    {
        var logger = CreateLogger();

        CheckRow(ScheduleCode, logger, new CellData("A2", "2026-01-01", "StartAt"), new CellData("B2", "2026-01-02", "EndAt"));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RowViolatingComparison_ThrowsWithBothCells()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckRow(
            ScheduleCode,
            logger,
            new CellData("A2", "2026-01-02", "StartAt"),
            new CellData("B2", "2026-01-02", "EndAt")));

        Assert.Contains("'EndAt'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("B2", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'StartAt'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("A2", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NullCell_SkipsComparison()
    {
        var logger = CreateLogger();

        CheckRow(ScheduleCode, logger, new CellData("A2", "2026-01-02", "StartAt"), new CellData("B2", string.Empty, "EndAt"));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NaN_IsNotAViolation_LikeTheLoader()
    {
        var logger = CreateLogger();

        // language=C#
        const string code = """
            [StaticDataRecord("Test", "TestSheet")]
            public sealed partial record MyRecord(float Min, [GreaterThan(nameof(Min))] float Max);
            """;

        CheckRow(code, logger, new CellData("A2", "1", "Min"), new CellData("B2", "NaN", "Max"));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RowWithoutHeaders_FailsInsteadOfSkippingTheComparison()
    {
        var logger = CreateLogger();

        Assert.Throws<InvalidOperationException>(() => CheckRow(
            ScheduleCode,
            logger,
            new CellData("A2", "2026-01-01"),
            new CellData("B2", "2026-01-02")));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NestedRecordArray_ComparesEachElement()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckRow(
            NestedArrayCode,
            logger,
            new CellData("A2", "1", "Spans[0].From"),
            new CellData("B2", "1", "Spans[0].To"),
            new CellData("C2", "5", "Spans[1].From"),
            new CellData("D2", "4", "Spans[1].To")));

        Assert.Contains("'Spans[1].To'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("D2", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("int Min, [GreaterThan(\"Missing\")] int Max", "Missing")]
    [InlineData("int Min, [GreaterThan(nameof(Max))] int Max", "Max")]
    [InlineData("int Min, [GreaterThan(nameof(Min))] long Max", "Min")]
    [InlineData("[Length(2)] ImmutableArray<int> Min, [GreaterThan(nameof(Min))] int Max", "Min")]
    [InlineData("string Min, [GreaterThan(nameof(Min))] string Max", "GreaterThan")]
    [InlineData("int Min, [GreaterThan(null!)] int Max", "GreaterThan")]
    public void InvalidDeclaration_IsRejectedLikeTheGenerator(string parameters, string messagePart)
    {
        var logger = CreateLogger();

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord({parameters});
                    """;

        var exception = Assert.Throws<InvalidAttributeUsageException>(() => SimpleCordParser.Parse(code, logger));

        Assert.Contains(messagePart, exception.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }

    private static void CheckRow(string code, ILogger logger, params CellData[] cells)
    {
        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var propertySchema in recordSchema.PropertySchemata)
            {
                propertySchema.CheckCompatibility(context);
            }

            ColumnComparisonChecker.Check(recordSchema.PropertySchemata, context);
        }
    }

    private TestOutputLogger<ColumnComparisonExtractionTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ColumnComparisonExtractionTests>() is not TestOutputLogger<ColumnComparisonExtractionTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
