using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Exceptions;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using SchemaInfoScanner.Schemata.TypedPropertySchemata;
using UnitTest.PropertySchemaCompatibilityTests.PrimitiveTypes;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.PropertySchemaCompatibilityTests;

public class IntervalExtractionTests(ITestOutputHelper testOutputHelper)
{
    // language=C#
    private const string EventCode = """
        [StaticDataRecord("Test", "TestSheet")]
        [Interval(nameof(StartAt), nameof(EndAt), GroupBy = nameof(EventGroup))]
        public sealed partial record MyRecord(
            int EventGroup,
            [DateTimeFormat("yyyy-MM-dd")] DateTime StartAt,
            [DateTimeFormat("yyyy-MM-dd")] [NullString("")] DateTime? EndAt);
        """;

    // language=C#
    private const string ExpCode = """
        [StaticDataRecord("Test", "TestSheet")]
        [Interval(nameof(StartExp), nameof(MaxExp), EndInclusive = true, AllowGap = false)]
        public sealed partial record MyRecord(long StartExp, long MaxExp);
        """;

    [Fact]
    public void IntervalsThatOnlyTouch_Pass_EvenWhenRowsAreOutOfOrder()
    {
        var logger = CreateLogger();

        CheckSheet(
            EventCode,
            logger,
            EventRow(2, "1", "2026-02-01", string.Empty),
            EventRow(3, "1", "2026-01-01", "2026-02-01"),
            EventRow(4, "2", "2026-01-15", "2026-03-01"));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void OverlapInTheSameGroup_ThrowsWithBothCells()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckSheet(
            EventCode,
            logger,
            EventRow(2, "1", "2026-01-01", "2026-02-01"),
            EventRow(3, "1", "2026-01-15", "2026-03-01")));

        Assert.Contains("C2", exception.Message, StringComparison.Ordinal);
        Assert.Contains("B3", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RowStartingAfterAnOpenEndedInterval_Throws()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckSheet(
            EventCode,
            logger,
            EventRow(2, "1", "2026-01-01", string.Empty),
            EventRow(3, "1", "2026-03-01", "2026-04-01")));

        Assert.Contains("C2", exception.Message, StringComparison.Ordinal);
        Assert.Contains("B3", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void StartAfterEnd_Throws()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckSheet(
            EventCode,
            logger,
            EventRow(2, "1", "2026-02-01", "2026-01-01")));

        Assert.Contains("B2", exception.Message, StringComparison.Ordinal);
        Assert.Contains("C2", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("100", true)]
    [InlineData("101", false)]
    [InlineData("102", false)]
    public void InclusiveEnds_RequireTheNextStartToFollowImmediately(string nextStart, bool isValid)
    {
        var logger = CreateLogger();
        var first = new[] { new CellData("A2", "0", "StartExp"), new CellData("B2", "99", "MaxExp") };
        var second = new[] { new CellData("A3", nextStart, "StartExp"), new CellData("B3", "199", "MaxExp") };

        if (isValid)
        {
            CheckSheet(ExpCode, logger, first, second);
        }
        else
        {
            var exception = Assert.Throws<InvalidOperationException>(() => CheckSheet(ExpCode, logger, first, second));
            Assert.Contains("A3", exception.Message, StringComparison.Ordinal);
        }

        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[Interval(\"Missing\", nameof(End))]", "int Start, int End", "Missing")]
    [InlineData("[Interval(nameof(Start), nameof(End), GroupBy = \"Missing\")]", "int Start, int End", "Missing")]
    [InlineData("[Interval(nameof(Start), nameof(Start))]", "int Start, int End", "Start")]
    [InlineData("[Interval(nameof(Start), nameof(End))]", "int Start, long End", "End")]
    [InlineData("[Interval(nameof(Start), nameof(End))]", "[NullString(\"\")] int? Start, int End", "Start")]
    [InlineData("[Interval(nameof(Start), nameof(End), GroupBy = nameof(Kind))]", "[NullString(\"\")] int? Kind, int Start, int End", "Kind")]
    [InlineData("[Interval(nameof(Start), nameof(End), GroupBy = nameof(Kind))]", "[NullString(\"-\")] string? Kind, int Start, int End", "Kind")]
    [InlineData("[Interval(nameof(Start), nameof(End), EndInclusive = true, AllowGap = false)]", "decimal Start, decimal End", "EndInclusive")]
    public void InvalidDeclaration_IsRejectedLikeTheGenerator(string attribute, string parameters, string messagePart)
    {
        var logger = CreateLogger();

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    {attribute}
                    public sealed partial record MyRecord({parameters});
                    """;

        var exception = Assert.Throws<InvalidAttributeUsageException>(() => SimpleCordParser.Parse(code, logger));

        Assert.Contains(messagePart, exception.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }

    private static CellData[] EventRow(int rowNumber, string eventGroup, string startAt, string endAt)
    {
        return
        [
            new CellData(FormattableString.Invariant($"A{rowNumber}"), eventGroup, "EventGroup"),
            new CellData(FormattableString.Invariant($"B{rowNumber}"), startAt, "StartAt"),
            new CellData(FormattableString.Invariant($"C{rowNumber}"), endAt, "EndAt"),
        ];
    }

    private static void CheckSheet(string code, ILogger logger, params CellData[][] rows)
    {
        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var recordSchema = Assert.Single(catalogs.RecordSchemaCatalog.StaticDataRecordSchemata);
        var intervalRows = IntervalChecker.CreateRows(recordSchema);
        Assert.NotNull(intervalRows);

        foreach (var cells in rows)
        {
            var context = CompatibilityContext.CreateNoCollect(catalogs, cells);
            foreach (var propertySchema in recordSchema.PropertySchemata)
            {
                propertySchema.CheckCompatibility(context);
            }

            intervalRows.Add(context);
        }

        intervalRows.Check();
    }

    private TestOutputLogger<IntervalExtractionTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<IntervalExtractionTests>() is not TestOutputLogger<IntervalExtractionTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
