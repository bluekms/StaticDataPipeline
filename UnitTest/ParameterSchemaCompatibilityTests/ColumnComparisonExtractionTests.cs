using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Exceptions;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using UnitTest.ParameterSchemaCompatibilityTests.PrimitiveTypes;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ParameterSchemaCompatibilityTests;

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

    // language=C#
    private const string NestedMapCode = """
        public sealed partial record KeyedSpan([Key] int Slot, int From, [GreaterThanOrEqual(nameof(From))] int To);

        [StaticDataRecord("Test", "TestSheet")]
        public sealed partial record MyRecord([Length(2)] FrozenDictionary<int, KeyedSpan> Spans);
        """;

    // 이름의 글자 순서로 견주는 구현이면 실패하도록, 선언 순서(S, A, B)가 사전 순서(A, B, S)와 다른 enum 을 쓴다.
    // language=C#
    private const string GradeCode = """
        public enum Grade
        {
            S,
            A,
            B,
        }

        [StaticDataRecord("Test", "TestSheet")]
        public sealed partial record MyRecord(
            Grade Best,
            [NullString("")] [GreaterThanOrEqual(nameof(Best))] Grade? Worst);
        """;

    [Theory]
    [InlineData("S", "B")]
    [InlineData("A", "A")]
    [InlineData("B", "")]
    public void Enum_ComparesByUnderlyingValue_Passes(string best, string worst)
    {
        var logger = CreateLogger();

        CheckRow(GradeCode, logger, new CellData("A2", best, "Best"), new CellData("B2", worst, "Worst"));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Enum_Violation_MessageShowsUnderlyingValues()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckRow(
            GradeCode,
            logger,
            new CellData("A2", "B", "Best"),
            new CellData("B2", "S", "Worst")));

        Assert.Contains("S=0", exception.Message, StringComparison.Ordinal);
        Assert.Contains("B=2", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    // language=C#
    private const string MaskCode = """
        public enum Mask : ulong
        {
            Low = 1,
            All = ulong.MaxValue,
        }

        [StaticDataRecord("Test", "TestSheet")]
        public sealed partial record MyRecord(
            Mask Min,
            [GreaterThanOrEqual(nameof(Min))] Mask Max);
        """;

    [Fact]
    public void UlongEnum_MemberBeyondLongRange_Passes_LikeTheLoader()
    {
        var logger = CreateLogger();

        CheckRow(MaskCode, logger, new CellData("A2", "Low", "Min"), new CellData("B2", "All", "Max"));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void UlongEnum_Violation_MessageShowsUnsignedValue_LikeTheLoader()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckRow(
            MaskCode,
            logger,
            new CellData("A2", "All", "Min"),
            new CellData("B2", "Low", "Max")));

        Assert.Contains("All=18446744073709551615", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Low=1", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    // language=C#
    private const string KeyMaskCode = """
        public enum Mask : ulong
        {
            Low = 1,
            All = ulong.MaxValue,
        }

        [StaticDataRecord("Test", "TestSheet")]
        public sealed partial record MyRecord(
            [Key] Mask Min,
            [GreaterThanOrEqual(nameof(Min))] Mask Max);
        """;

    [Fact]
    public void UlongKeyEnum_IntegerCellBeyondLongRange_Passes_LikeTheLoader()
    {
        var logger = CreateLogger();

        CheckRow(KeyMaskCode, logger, new CellData("A2", "9223372036854775808", "Min"), new CellData("B2", "All", "Max"));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void UlongKeyEnum_IntegerCellViolation_MessageShowsTheCellOnce_LikeTheLoader()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckRow(
            KeyMaskCode,
            logger,
            new CellData("A2", "9223372036854775808", "Min"),
            new CellData("B2", "Low", "Max")));

        Assert.Contains("9223372036854775808", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("9223372036854775808=", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Low=1", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void EnumMemberWithoutConstantValue_MessageNamesTheComparison()
    {
        var logger = CreateLogger();

        // language=C#
        const string code = """
            public enum Broken
            {
                A = 1,
                B = Missing,
            }

            [StaticDataRecord("Test", "TestSheet")]
            public sealed partial record MyRecord(
                Broken Min,
                [GreaterThanOrEqual(nameof(Min))] Broken Max);
            """;

        var exception = Assert.Throws<InvalidOperationException>(() => CheckRow(
            code,
            logger,
            new CellData("A2", "A", "Min"),
            new CellData("B2", "B", "Max")));

        Assert.Contains("'B'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("[GreaterThanOrEqual]", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    // language=C#
    private const string DeltaCode = """
        public enum Delta : sbyte
        {
            Down = -5,
            Zero = 0,
        }

        [StaticDataRecord("Test", "TestSheet")]
        public sealed partial record MyRecord(
            Delta Min,
            [GreaterThanOrEqual(nameof(Min))] Delta Max);
        """;

    [Fact]
    public void SignedEnum_NegativeMember_Passes_LikeTheLoader()
    {
        var logger = CreateLogger();

        CheckRow(DeltaCode, logger, new CellData("A2", "Down", "Min"), new CellData("B2", "Zero", "Max"));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void SignedEnum_Violation_MessageShowsNegativeValue_LikeTheLoader()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckRow(
            DeltaCode,
            logger,
            new CellData("A2", "Zero", "Min"),
            new CellData("B2", "Down", "Max")));

        Assert.Contains("Down=-5", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Zero=0", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("char", "", "A", "B", true)]
    [InlineData("char", "", "a", "B", false)]
    [InlineData("sbyte", "", "-5", "-4", true)]
    [InlineData("sbyte", "", "-4", "-5", false)]
    [InlineData("uint", "", "3000000000", "4000000000", true)]
    [InlineData("uint", "", "4000000000", "3000000000", false)]
    [InlineData("ulong", "", "9223372036854775808", "18446744073709551615", true)]
    [InlineData("ulong", "", "18446744073709551615", "9223372036854775808", false)]
    [InlineData("double", "", "0.1", "0.2", true)]
    [InlineData("double", "", "-1.5", "-2.5", false)]
    [InlineData("DateOnly", "[DateTimeFormat(\"yyyy-MM-dd\")]", "2026-01-31", "2026-02-01", true)]
    [InlineData("DateOnly", "[DateTimeFormat(\"yyyy-MM-dd\")]", "2026-02-01", "2026-01-31", false)]
    [InlineData("TimeOnly", "[DateTimeFormat(\"HH:mm\")]", "09:00", "18:00", true)]
    [InlineData("TimeOnly", "[DateTimeFormat(\"HH:mm\")]", "22:00", "02:00", false)]
    [InlineData("TimeSpan", "[TimeSpanFormat(@\"hh\\:mm\")]", "01:00", "02:30", true)]
    [InlineData("TimeSpan", "[TimeSpanFormat(@\"hh\\:mm\")]", "02:30", "02:30", false)]
    [InlineData("DateTimeOffset", "[DateTimeFormat(\"yyyy-MM-dd HH:mm zzz\")]", "2026-01-01 09:00 +09:00", "2026-01-01 01:00 +00:00", true)]
    [InlineData("DateTimeOffset", "[DateTimeFormat(\"yyyy-MM-dd HH:mm zzz\")]", "2026-01-01 01:00 +00:00", "2026-01-01 09:00 +09:00", false)]
    public void GreaterThan_ComparesEachSupportedType_LikeTheLoader(
        string type,
        string format,
        string min,
        string max,
        bool isValid)
    {
        var logger = CreateLogger();

        // language=C#
        var code = $"""
                    [StaticDataRecord("Test", "TestSheet")]
                    public sealed partial record MyRecord(
                        {format} {type} Min,
                        {format} [GreaterThan(nameof(Min))] {type} Max);
                    """;
        var cells = new[] { new CellData("A2", min, "Min"), new CellData("B2", max, "Max") };

        if (isValid)
        {
            CheckRow(code, logger, cells);
        }
        else
        {
            Assert.Throws<InvalidOperationException>(() => CheckRow(code, logger, cells));
        }

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void MapValueRecord_ComparesEachValue()
    {
        var logger = CreateLogger();

        var exception = Assert.Throws<InvalidOperationException>(() => CheckRow(
            NestedMapCode,
            logger,
            new CellData("A2", "10", "Spans[0].Slot"),
            new CellData("B2", "1", "Spans[0].From"),
            new CellData("C2", "1", "Spans[0].To"),
            new CellData("D2", "20", "Spans[1].Slot"),
            new CellData("E2", "5", "Spans[1].From"),
            new CellData("F2", "4", "Spans[1].To")));

        Assert.Contains("'Spans[1].To'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("F2", exception.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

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
    [InlineData("bool Min, [GreaterThan(nameof(Min))] bool Max", "GreaterThan")]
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

    [Fact]
    public void SameComparisonOnBothColumns_WarnsOnceAtTheLaterColumn()
    {
        var logger = CreateLogger();

        // language=C#
        const string code = """
            [StaticDataRecord("Test", "TestSheet")]
            public sealed partial record MyRecord(
                [LessThanOrEqual(nameof(Max))] int Min,
                [GreaterThanOrEqual(nameof(Min))] int Max);
            """;

        SimpleCordParser.Parse(code, logger);

        var log = Assert.Single(logger.Logs);
        Assert.Equal(LogLevel.Warning, log.LogLevel);
        Assert.Contains("'Max'", log.Message, StringComparison.Ordinal);
        Assert.Contains("'MyRecord'", log.Message, StringComparison.Ordinal);
        Assert.Contains("'Min'", log.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GreaterAndLessOnOneColumn_DoesNotWarn()
    {
        var logger = CreateLogger();

        // language=C#
        const string code = """
            [StaticDataRecord("Test", "TestSheet")]
            public sealed partial record MyRecord(
                int Min,
                int Max,
                [GreaterThanOrEqual(nameof(Min))] [LessThanOrEqual(nameof(Max))] int Value);
            """;

        SimpleCordParser.Parse(code, logger);

        Assert.Empty(logger.Logs);
    }

    private static void CheckRow(string code, ILogger logger, params CellData[] cells)
    {
        var catalogs = RangeAttributeTestHelpers.CreateCatalogs(code, logger);
        var context = CompatibilityContext.CreateNoCollect(catalogs, cells);

        foreach (var recordSchema in catalogs.RecordSchemaCatalog.StaticDataRecordSchemata)
        {
            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                parameterSchema.CheckCompatibility(context);
            }

            ColumnComparisonChecker.Check(recordSchema.ParameterSchemata, context);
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
