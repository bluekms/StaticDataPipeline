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
