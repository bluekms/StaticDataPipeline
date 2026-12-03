using System.Globalization;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Csv;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.CsvMappingBehaviorTests;

public partial class TypedRangeMappingTests(ITestOutputHelper testOutputHelper)
{
    public enum Grade
    {
        Low,
        Mid,
        High,
        Extreme,
    }

    [StaticDataRecord("TypedRange", "Enum")]
    public sealed partial record EnumRangeRecord(
        int Id,
        [Range(typeof(Grade), "Low", "High")] Grade Grade);

    [Fact]
    public void EnumValueInRange_Maps()
    {
        var logger = CreateLogger();

        var csv = "Id,Grade\n1,Mid";
        var record = Assert.Single(CsvLoader.Parse(csv, EnumRangeRecord.MapFromCsvRow));
        Assert.Equal(Grade.Mid, record.Grade);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void EnumValueOutOfRange_Throws()
    {
        var logger = CreateLogger();

        var csv = "Id,Grade\n1,Extreme";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, EnumRangeRecord.MapFromCsvRow));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
        Assert.Empty(logger.Logs);
    }

    public enum Mask : ulong
    {
        Low = 1,
        High = 0x8000000000000000,
        All = ulong.MaxValue,
    }

    [StaticDataRecord("TypedRange", "UlongEnum")]
    public sealed partial record UlongEnumRangeRecord(
        [Key] [Range(typeof(Mask), "High", "18446744073709551615")] Mask Id);

    [Theory]
    [InlineData("High", true)]
    [InlineData("All", true)]
    [InlineData("18446744073709551615", true)]
    [InlineData("Low", false)]
    [InlineData("9223372036854775807", false)]
    public void UlongEnumBeyondLongRange_ComparesByUnderlyingValue_LikeTheExtractor(string cell, bool isValid)
    {
        var logger = CreateLogger();

        var csv = "Id\n" + cell;
        var exception = Record.Exception(() => CsvLoader.Parse(csv, UlongEnumRangeRecord.MapFromCsvRow));

        if (isValid)
        {
            Assert.Null(exception);
        }
        else
        {
            Assert.IsType<ArgumentOutOfRangeException>(exception!.InnerException);
        }

        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("TypedRange", "String")]
    public sealed partial record StringRangeRecord(
        int Id,
        [Range(typeof(string), "apple", "zebra")] string Fruit);

    [Theory]
    [InlineData("apple")]
    [InlineData("mango")]
    [InlineData("zebra")]
    public void StringValueInLexicalRange_Maps(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Fruit\n1,{cell}";
        var record = Assert.Single(CsvLoader.Parse(csv, StringRangeRecord.MapFromCsvRow));
        Assert.Equal(cell, record.Fruit);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ant")]
    [InlineData("zzz")]
    public void StringValueOutOfLexicalRange_Throws(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Fruit\n1,{cell}";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, StringRangeRecord.MapFromCsvRow));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("TypedRange", "DateTime")]
    public sealed partial record DateTimeRangeRecord(
        int Id,
        [DateTimeFormat("yyyy-MM-dd")]
        [Range(typeof(DateTime), "2020-01-01", "2020-12-31")] DateTime Date);

    [Theory]
    [InlineData("2020-01-01")]
    [InlineData("2020-06-15")]
    [InlineData("2020-12-31")]
    public void DateTimeValueInRange_Maps(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Date\n1,{cell}";
        var record = Assert.Single(CsvLoader.Parse(csv, DateTimeRangeRecord.MapFromCsvRow));
        Assert.Equal(DateTime.ParseExact(cell, "yyyy-MM-dd", CultureInfo.InvariantCulture), record.Date);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("2019-12-31")]
    [InlineData("2021-01-01")]
    public void DateTimeValueOutOfRange_Throws(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Date\n1,{cell}";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, DateTimeRangeRecord.MapFromCsvRow));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("TypedRange", "TimeSpan")]
    public sealed partial record TimeSpanRangeRecord(
        int Id,
        [TimeSpanFormat(@"hh\:mm\:ss")]
        [Range(typeof(TimeSpan), "00:00:00", "01:00:00")] TimeSpan Duration);

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("00:30:00")]
    [InlineData("01:00:00")]
    public void TimeSpanValueInRange_Maps(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Duration\n1,{cell}";
        var record = Assert.Single(CsvLoader.Parse(csv, TimeSpanRangeRecord.MapFromCsvRow));
        Assert.Equal(TimeSpan.ParseExact(cell, @"hh\:mm\:ss", CultureInfo.InvariantCulture), record.Duration);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("01:00:01")]
    [InlineData("02:00:00")]
    public void TimeSpanValueOutOfRange_Throws(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Duration\n1,{cell}";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, TimeSpanRangeRecord.MapFromCsvRow));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("TypedRange", "Numeric")]
    public sealed partial record NumericTypedRangeRecord(
        int Id,
        [Range(typeof(long), "1", "10")] long Level);

    [Theory]
    [InlineData("1")]
    [InlineData("5")]
    [InlineData("10")]
    public void NumericTypedValueInRange_Maps(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Level\n1,{cell}";
        var record = Assert.Single(CsvLoader.Parse(csv, NumericTypedRangeRecord.MapFromCsvRow));
        Assert.Equal(long.Parse(cell, CultureInfo.InvariantCulture), record.Level);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("11")]
    public void NumericTypedValueOutOfRange_Throws(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Level\n1,{cell}";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, NumericTypedRangeRecord.MapFromCsvRow));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("TypedRange", "Char")]
    public sealed partial record CharRangeRecord(
        int Id,
        [Range(typeof(char), "A", "E")] char Rank);

    [Theory]
    [InlineData("A")]
    [InlineData("C")]
    [InlineData("E")]
    public void CharValueInRange_Maps(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Rank\n1,{cell}";
        var record = Assert.Single(CsvLoader.Parse(csv, CharRangeRecord.MapFromCsvRow));
        Assert.Equal(cell[0], record.Rank);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("F")]
    [InlineData("a")]
    [InlineData("@")]
    public void CharValueOutOfRange_Throws(string cell)
    {
        var logger = CreateLogger();

        var csv = $"Id,Rank\n1,{cell}";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, CharRangeRecord.MapFromCsvRow));
        var inner = Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
        Assert.Contains("'A'", inner.Message, StringComparison.Ordinal);
        Assert.Contains("'E'", inner.Message, StringComparison.Ordinal);
        Assert.Contains("'" + cell + "'", inner.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [StaticDataRecord("TypedRange", "NullableChar")]
    public sealed partial record NullableCharRangeRecord(
        int Id,
        [NullString("")] [Range(typeof(char), "A", "E")] char? Rank);

    [Fact]
    public void NullableCharEmptyCell_MapsToNull()
    {
        var logger = CreateLogger();

        var csv = "Id,Rank\n1,";
        var record = Assert.Single(CsvLoader.Parse(csv, NullableCharRangeRecord.MapFromCsvRow));
        Assert.Null(record.Rank);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NullableCharValueOutOfRange_Throws()
    {
        var logger = CreateLogger();

        var csv = "Id,Rank\n1,F";
        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse(csv, NullableCharRangeRecord.MapFromCsvRow));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
        Assert.Empty(logger.Logs);
    }

    private TestOutputLogger<TypedRangeMappingTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<TypedRangeMappingTests>() is not TestOutputLogger<TypedRangeMappingTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
