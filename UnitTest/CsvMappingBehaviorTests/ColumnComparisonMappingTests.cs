using System.Collections.Frozen;
using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Csv;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.CsvMappingBehaviorTests;

public partial class ColumnComparisonMappingTests(ITestOutputHelper testOutputHelper)
{
    [StaticDataRecord("Compare", "GreaterThan")]
    public sealed partial record ScheduleRecord(
        int Id,
        [DateTimeFormat("yyyy-MM-dd")] DateTime StartAt,
        [DateTimeFormat("yyyy-MM-dd")] [GreaterThan(nameof(StartAt))] DateTime EndAt);

    [StaticDataRecord("Compare", "GreaterThanOrEqual")]
    public sealed partial record BoundsRecord(
        int Id,
        int Min,
        [GreaterThanOrEqual(nameof(Min))] int Max);

    [StaticDataRecord("Compare", "LessThan")]
    public sealed partial record ForwardReferenceRecord(
        int Id,
        [LessThan(nameof(Max))] long Min,
        long Max);

    [StaticDataRecord("Compare", "LessThanOrEqual")]
    public sealed partial record RatioRecord(
        int Id,
        [LessThanOrEqual(nameof(Max))] decimal Min,
        decimal Max);

    [StaticDataRecord("Compare", "Nullable")]
    public sealed partial record OpenEndedRecord(
        int Id,
        int Min,
        [NullString("")] [GreaterThan(nameof(Min))] int? Max);

    [StaticDataRecord("Compare", "ColumnName")]
    public sealed partial record RenamedColumnRecord(
        int Id,
        [ColumnName("Begin")] int Start,
        [ColumnName("Finish")] [GreaterThan(nameof(Start))] int End);

    public sealed partial record Span(int From, [GreaterThan(nameof(From))] int To);

    [StaticDataRecord("Compare", "Nested")]
    public sealed partial record NestedSpanRecord(int Id, Span Span);

    [StaticDataRecord("Compare", "NestedArray")]
    public sealed partial record SpanArrayRecord(int Id, [Length(2)] ImmutableArray<Span> Spans);

    public sealed partial record KeyedSpan([Key] int Slot, int From, [GreaterThan(nameof(From))] int To);

    [StaticDataRecord("Compare", "NestedMap")]
    public sealed partial record SpanMapRecord(int Id, [Length(2)] FrozenDictionary<int, KeyedSpan> Spans);

    // 이름의 글자 순서로 견주는 구현이면 실패하도록, 선언 순서(S, A, B)가 사전 순서(A, B, S)와 다른 enum 을 쓴다.
    public enum Grade
    {
        S,
        A,
        B,
    }

    [StaticDataRecord("Compare", "Enum")]
    public sealed partial record GradeRangeRecord(
        int Id,
        Grade Best,
        [NullString("")] [GreaterThanOrEqual(nameof(Best))] Grade? Worst);

    [Theory]
    [InlineData("S", "B")]
    [InlineData("A", "A")]
    [InlineData("B", "")]
    public void Enum_ComparesByUnderlyingValue_Maps(string best, string worst)
    {
        var logger = CreateLogger();

        var csv = "Id,Best,Worst\n1," + best + "," + worst;
        Assert.Single(CsvLoader.Parse(csv, GradeRangeRecord.MapFromCsvRow));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Enum_Violation_MessageShowsUnderlyingValues()
    {
        var logger = CreateLogger();

        var csv = "Id,Best,Worst\n1,B,S";
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, GradeRangeRecord.MapFromCsvRow));

        Assert.Contains("S=0", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Contains("B=2", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    public enum Mask : ulong
    {
        Low = 1,
        All = ulong.MaxValue,
    }

    [StaticDataRecord("Compare", "UlongEnum")]
    public sealed partial record MaskRangeRecord(
        int Id,
        Mask Min,
        [GreaterThanOrEqual(nameof(Min))] Mask Max);

    [Fact]
    public void UlongEnum_MemberBeyondLongRange_Maps()
    {
        var logger = CreateLogger();

        var csv = "Id,Min,Max\n1,Low,All";
        Assert.Single(CsvLoader.Parse(csv, MaskRangeRecord.MapFromCsvRow));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void UlongEnum_Violation_MessageShowsUnsignedValue()
    {
        var logger = CreateLogger();

        var csv = "Id,Min,Max\n1,All,Low";
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, MaskRangeRecord.MapFromCsvRow));

        Assert.Contains("All=18446744073709551615", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Contains("Low=1", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("Compare", "UlongKeyEnum")]
    public sealed partial record KeyMaskRangeRecord(
        [Key] Mask Min,
        [GreaterThanOrEqual(nameof(Min))] Mask Max);

    [Fact]
    public void UlongKeyEnum_IntegerCellBeyondLongRange_Maps()
    {
        var logger = CreateLogger();

        var csv = "Min,Max\n9223372036854775808,All";
        Assert.Single(CsvLoader.Parse(csv, KeyMaskRangeRecord.MapFromCsvRow));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void UlongKeyEnum_IntegerCellViolation_MessageShowsTheCellOnce()
    {
        var logger = CreateLogger();

        var csv = "Min,Max\n9223372036854775808,Low";
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, KeyMaskRangeRecord.MapFromCsvRow));

        Assert.Contains("9223372036854775808", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("9223372036854775808=", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Contains("Low=1", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    public enum Delta : sbyte
    {
        Down = -5,
        Zero = 0,
    }

    [StaticDataRecord("Compare", "SignedEnum")]
    public sealed partial record DeltaRangeRecord(
        int Id,
        Delta Min,
        [GreaterThanOrEqual(nameof(Min))] Delta Max);

    [Fact]
    public void SignedEnum_NegativeMember_Maps()
    {
        var logger = CreateLogger();

        var csv = "Id,Min,Max\n1,Down,Zero";
        Assert.Single(CsvLoader.Parse(csv, DeltaRangeRecord.MapFromCsvRow));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void SignedEnum_Violation_MessageShowsNegativeValue()
    {
        var logger = CreateLogger();

        var csv = "Id,Min,Max\n1,Zero,Down";
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, DeltaRangeRecord.MapFromCsvRow));

        Assert.Contains("Down=-5", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Contains("Zero=0", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("Compare", "Char")]
    public sealed partial record CharRangeRecord(int Id, char Min, [GreaterThan(nameof(Min))] char Max);

    [StaticDataRecord("Compare", "SByte")]
    public sealed partial record SByteRangeRecord(int Id, sbyte Min, [GreaterThan(nameof(Min))] sbyte Max);

    [StaticDataRecord("Compare", "UInt32")]
    public sealed partial record UInt32RangeRecord(int Id, uint Min, [GreaterThan(nameof(Min))] uint Max);

    [StaticDataRecord("Compare", "UInt64")]
    public sealed partial record UInt64RangeRecord(int Id, ulong Min, [GreaterThan(nameof(Min))] ulong Max);

    [StaticDataRecord("Compare", "Double")]
    public sealed partial record DoubleRangeRecord(int Id, double Min, [GreaterThan(nameof(Min))] double Max);

    [StaticDataRecord("Compare", "DateOnly")]
    public sealed partial record DateOnlyRangeRecord(
        int Id,
        [DateTimeFormat("yyyy-MM-dd")] DateOnly Min,
        [DateTimeFormat("yyyy-MM-dd")] [GreaterThan(nameof(Min))] DateOnly Max);

    [StaticDataRecord("Compare", "TimeOnly")]
    public sealed partial record TimeOnlyRangeRecord(
        int Id,
        [DateTimeFormat("HH:mm")] TimeOnly Min,
        [DateTimeFormat("HH:mm")] [GreaterThan(nameof(Min))] TimeOnly Max);

    [StaticDataRecord("Compare", "TimeSpan")]
    public sealed partial record TimeSpanRangeRecord(
        int Id,
        [TimeSpanFormat(@"hh\:mm")] TimeSpan Min,
        [TimeSpanFormat(@"hh\:mm")] [GreaterThan(nameof(Min))] TimeSpan Max);

    [StaticDataRecord("Compare", "DateTimeOffset")]
    public sealed partial record DateTimeOffsetRangeRecord(
        int Id,
        [DateTimeFormat("yyyy-MM-dd HH:mm zzz")] DateTimeOffset Min,
        [DateTimeFormat("yyyy-MM-dd HH:mm zzz")] [GreaterThan(nameof(Min))] DateTimeOffset Max);

    [Theory]
    [InlineData("char", "A", "B", true)]
    [InlineData("char", "a", "B", false)]
    [InlineData("sbyte", "-5", "-4", true)]
    [InlineData("sbyte", "-4", "-5", false)]
    [InlineData("uint", "3000000000", "4000000000", true)]
    [InlineData("uint", "4000000000", "3000000000", false)]
    [InlineData("ulong", "9223372036854775808", "18446744073709551615", true)]
    [InlineData("ulong", "18446744073709551615", "9223372036854775808", false)]
    [InlineData("double", "0.1", "0.2", true)]
    [InlineData("double", "-1.5", "-2.5", false)]
    [InlineData("DateOnly", "2026-01-31", "2026-02-01", true)]
    [InlineData("DateOnly", "2026-02-01", "2026-01-31", false)]
    [InlineData("TimeOnly", "09:00", "18:00", true)]
    [InlineData("TimeOnly", "22:00", "02:00", false)]
    [InlineData("TimeSpan", "01:00", "02:30", true)]
    [InlineData("TimeSpan", "02:30", "02:30", false)]
    [InlineData("DateTimeOffset", "2026-01-01 09:00 +09:00", "2026-01-01 01:00 +00:00", true)]
    [InlineData("DateTimeOffset", "2026-01-01 01:00 +00:00", "2026-01-01 09:00 +09:00", false)]
    public void GreaterThan_ComparesEachSupportedType(string type, string min, string max, bool isValid)
    {
        var logger = CreateLogger();

        var csv = "Id,Min,Max\n1," + min + "," + max;
        switch (type)
        {
            case "char":
                AssertMaps(csv, CharRangeRecord.MapFromCsvRow, isValid);
                break;
            case "sbyte":
                AssertMaps(csv, SByteRangeRecord.MapFromCsvRow, isValid);
                break;
            case "uint":
                AssertMaps(csv, UInt32RangeRecord.MapFromCsvRow, isValid);
                break;
            case "ulong":
                AssertMaps(csv, UInt64RangeRecord.MapFromCsvRow, isValid);
                break;
            case "double":
                AssertMaps(csv, DoubleRangeRecord.MapFromCsvRow, isValid);
                break;
            case "DateOnly":
                AssertMaps(csv, DateOnlyRangeRecord.MapFromCsvRow, isValid);
                break;
            case "TimeOnly":
                AssertMaps(csv, TimeOnlyRangeRecord.MapFromCsvRow, isValid);
                break;
            case "TimeSpan":
                AssertMaps(csv, TimeSpanRangeRecord.MapFromCsvRow, isValid);
                break;
            case "DateTimeOffset":
                AssertMaps(csv, DateTimeOffsetRangeRecord.MapFromCsvRow, isValid);
                break;
            default:
                throw new InvalidOperationException("테스트가 모르는 타입이다: " + type);
        }

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void GreaterThan_EndAfterStart_Maps()
    {
        var logger = CreateLogger();

        var csv = "Id,StartAt,EndAt\n1,2026-01-01,2026-01-02";
        var record = Assert.Single(CsvLoader.Parse(csv, ScheduleRecord.MapFromCsvRow));

        Assert.Equal(new DateTime(2026, 1, 2), record.EndAt);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("2026-01-01", "2026-01-01")]
    [InlineData("2026-01-02", "2026-01-01")]
    public void GreaterThan_EndNotAfterStart_Throws(string start, string end)
    {
        var logger = CreateLogger();

        var csv = $"Id,StartAt,EndAt\n1,{start},{end}";
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, ScheduleRecord.MapFromCsvRow));

        var inner = Assert.IsType<ArgumentException>(exception.InnerException);
        Assert.Contains("'EndAt'", inner.Message, StringComparison.Ordinal);
        Assert.Contains(end, inner.Message, StringComparison.Ordinal);
        Assert.Contains("'StartAt'", inner.Message, StringComparison.Ordinal);
        Assert.Contains(start, inner.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("1", "1", true)]
    [InlineData("1", "2", true)]
    [InlineData("2", "1", false)]
    public void GreaterThanOrEqual_AcceptsEqual(string min, string max, bool isValid)
    {
        var logger = CreateLogger();

        AssertMaps($"Id,Min,Max\n1,{min},{max}", BoundsRecord.MapFromCsvRow, isValid);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("1", "2", true)]
    [InlineData("2", "2", false)]
    [InlineData("3", "2", false)]
    public void LessThan_OnEarlierParameter_ComparesWithLaterParameter(string min, string max, bool isValid)
    {
        var logger = CreateLogger();

        AssertMaps($"Id,Min,Max\n1,{min},{max}", ForwardReferenceRecord.MapFromCsvRow, isValid);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("0.5", "0.5", true)]
    [InlineData("0.4", "0.5", true)]
    [InlineData("0.6", "0.5", false)]
    public void LessThanOrEqual_AcceptsEqual(string min, string max, bool isValid)
    {
        var logger = CreateLogger();

        AssertMaps($"Id,Min,Max\n1,{min},{max}", RatioRecord.MapFromCsvRow, isValid);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("Compare", "Float")]
    public sealed partial record FloatBoundsRecord(int Id, float Min, [GreaterThan(nameof(Min))] float Max);

    [Fact]
    public void NaN_IsNotAViolation()
    {
        var logger = CreateLogger();

        AssertMaps("Id,Min,Max\n1,1,NaN", FloatBoundsRecord.MapFromCsvRow, isValid: true);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NullValue_SkipsComparison()
    {
        var logger = CreateLogger();

        var csv = "Id,Min,Max\n1,10,";
        var record = Assert.Single(CsvLoader.Parse(csv, OpenEndedRecord.MapFromCsvRow));

        Assert.Null(record.Max);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NullableValue_WhenPresent_IsCompared()
    {
        var logger = CreateLogger();

        AssertMaps("Id,Min,Max\n1,10,10", OpenEndedRecord.MapFromCsvRow, isValid: false);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Message_UsesColumnNames()
    {
        var logger = CreateLogger();

        var csv = "Id,Begin,Finish\n1,5,5";
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, RenamedColumnRecord.MapFromCsvRow));

        Assert.Contains("'Finish'", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Contains("'Begin'", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NestedRecord_ComparesItsOwnColumns()
    {
        var logger = CreateLogger();

        AssertMaps("Id,Span.From,Span.To\n1,1,2", NestedSpanRecord.MapFromCsvRow, isValid: true);

        var csv = "Id,Span.From,Span.To\n1,2,2";
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, NestedSpanRecord.MapFromCsvRow));

        Assert.Contains("'Span.To'", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Contains("'Span.From'", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NestedRecordArray_ComparesEachElement()
    {
        var logger = CreateLogger();

        var csv = "Id,Spans[0].From,Spans[0].To,Spans[1].From,Spans[1].To\n1,1,2,9,3";
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, SpanArrayRecord.MapFromCsvRow));

        Assert.Contains("'Spans[1].To'", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void MapValueRecord_ComparesEachValue()
    {
        var logger = CreateLogger();

        var header = "Id,Spans[0].Slot,Spans[0].From,Spans[0].To,Spans[1].Slot,Spans[1].From,Spans[1].To";
        var csv = header + "\n1,10,1,2,20,9,3";
        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, SpanMapRecord.MapFromCsvRow));

        Assert.Contains("'Spans[1].To'", exception.InnerException!.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    private static void AssertMaps<T>(string csv, Func<CsvHeaderIndex, string[], T> mapper, bool isValid)
    {
        if (isValid)
        {
            Assert.Single(CsvLoader.Parse(csv, mapper));

            return;
        }

        var exception = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, mapper));
        Assert.IsType<ArgumentException>(exception.InnerException);
    }

    private TestOutputLogger<ColumnComparisonMappingTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ColumnComparisonMappingTests>() is not TestOutputLogger<ColumnComparisonMappingTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
