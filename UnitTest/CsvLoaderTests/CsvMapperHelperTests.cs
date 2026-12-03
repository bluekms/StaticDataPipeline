using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using Sdp.Csv;
using UnitTest.Utility;
using Xunit.Abstractions;
using SdpMessages = Sdp.Resources.Messages;

namespace UnitTest.CsvLoaderTests;

public class CsvMapperHelperTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void ParseInt32_RejectsThousandsSeparator_WithColumnAndType()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<FormatException>(() => CsvMapperHelper.ParseInt32("1,000", "Level"));

        Assert.Equal(Format(SdpMessages.Composite.CellValueInvalid, "1,000", "int", "Level"), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ParseInt32_Overflow_IsReportedAsInvalidCell()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<FormatException>(() => CsvMapperHelper.ParseInt32("99999999999", "Level"));

        Assert.Equal(Format(SdpMessages.Composite.CellValueInvalid, "99999999999", "int", "Level"), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ParseSingle_AcceptsThousandsSeparatorAndExponent()
    {
        var logger = CreateLogger();

        Assert.Equal(1000.5f, CsvMapperHelper.ParseSingle("1,000.5", "Rate"));
        Assert.Equal(1500f, CsvMapperHelper.ParseSingle("1.5e3", "Rate"));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ParseDateTime_WrongFormat_ReportsFormat()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<FormatException>(() => CsvMapperHelper.ParseDateTime("2024/01/02", "yyyy-MM-dd", "Start"));

        Assert.Equal(Format(SdpMessages.Composite.CellValueInvalidFormatExample, "2024/01/02", "DateTime", "yyyy-MM-dd", "Start", "2026-01-02"), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ParseGuid_Invalid_ReportsColumn()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<FormatException>(() => CsvMapperHelper.ParseGuid("not-a-guid", "Id"));

        Assert.Equal(Format(SdpMessages.Composite.CellValueInvalid, "not-a-guid", "Guid", "Id"), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ValueOutOfRange_ReportsColumnBoundsAndValue_WithoutRuntimeSuffix()
    {
        var logger = CreateLogger();

        var ex = Assert.IsType<ArgumentOutOfRangeException>(CsvMapperHelper.ValueOutOfRange("Level", "1", "9", 10));

        Assert.Null(ex.ParamName);
        Assert.Null(ex.ActualValue);
        Assert.Equal(Format(SdpMessages.Composite.MappedValueOutOfRange, "Level", "1", "9", "10"), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void DuplicateSetValue_FormatsValueInvariantly()
    {
        var logger = CreateLogger();
        var savedCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");

        try
        {
            var ex = CsvMapperHelper.DuplicateSetValue(1.5, "Rates");

            Assert.Equal(Format(SdpMessages.Composite.MappedDuplicateSetValue, "'1.5'", "Rates"), ex.Message);
        }
        finally
        {
            CultureInfo.CurrentCulture = savedCulture;
        }

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void CountOutOfRange_ReportsBoundsAndActualCount()
    {
        var logger = CreateLogger();

        var ex = CsvMapperHelper.CountOutOfRange("Tags", 1, 3, 4);

        Assert.IsType<ArgumentException>(ex);
        Assert.Equal(Format(SdpMessages.Composite.MappedCountOutOfRange, "Tags", 1, 3, 4), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void CountOutOfRange_SameMinAndMax_SaysExactCount()
    {
        var logger = CreateLogger();

        var ex = CsvMapperHelper.CountOutOfRange("Tags", 3, 3, 4);

        Assert.IsType<ArgumentException>(ex);
        Assert.Equal(Format(SdpMessages.Composite.MappedCountNotExact, "Tags", 3, 3, 4), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void PatternMismatch_ReportsColumnAndPattern_WithoutRuntimeSuffix()
    {
        var logger = CreateLogger();

        var ex = Assert.IsType<ArgumentException>(CsvMapperHelper.PatternMismatch("sword.jpg", "IconPath", "^icons/"));

        Assert.Null(ex.ParamName);
        Assert.Equal(Format(SdpMessages.Composite.MappedValuePatternMismatch, "sword.jpg", "IconPath", "^icons/"), ex.Message);
        Assert.Contains("'^icons/'", ex.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NonContiguousIndex_NamesTheMissingColumnAndTheExpectedRange()
    {
        var logger = CreateLogger();

        var ex = CsvMapperHelper.NonContiguousIndex(1, 2, "Wrap.Scores");

        Assert.Contains("'Wrap.Scores[1]'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("'Wrap.Scores[0]'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("'Wrap.Scores[2]'", ex.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void ParseTimeSpan_WrongFormat_ShowsAnExampleInThatFormat()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<FormatException>(() => CsvMapperHelper.ParseTimeSpan("90m", "hh\\:mm\\:ss", "Cooldown"));

        Assert.Equal(Format(SdpMessages.Composite.CellValueInvalidFormatExample, "90m", "TimeSpan", "hh\\:mm\\:ss", "Cooldown", "04:05:06"), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void DuplicateHeader_FailsNamingFileHeaderAndBothPositions()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse("Id,Name,Id\n1,a,2", (_, values) => values[0], "items.csv"));

        Assert.Equal("[items.csv] " + Format(SdpMessages.Composite.CsvDuplicateHeader, "Id", 3, 1), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void FormatExamples_AreTheSameValuesTheExtractorShows()
    {
        var logger = CreateLogger();
        const string dateFormat = "yyyy-MM-dd HH:mm:ss";
        const string offsetFormat = "yyyy-MM-dd HH:mm:ss zzz";
        const string spanFormat = "d\\.hh\\:mm\\:ss";

        var dateTime = Assert.Throws<FormatException>(() => CsvMapperHelper.ParseDateTime("x", dateFormat, "At"));
        var dateTimeOffset = Assert.Throws<FormatException>(() => CsvMapperHelper.ParseDateTimeOffset("x", offsetFormat, "At"));
        var timeSpan = Assert.Throws<FormatException>(() => CsvMapperHelper.ParseTimeSpan("x", spanFormat, "Span"));

        Assert.Contains(CellValueErrors.SampleDateTime.ToString(dateFormat, CultureInfo.InvariantCulture), dateTime.Message, StringComparison.Ordinal);
        Assert.Contains(CellValueErrors.SampleDateTimeOffset.ToString(offsetFormat, CultureInfo.InvariantCulture), dateTimeOffset.Message, StringComparison.Ordinal);
        Assert.Contains(CellValueErrors.SampleTimeSpan.ToString(spanFormat, CultureInfo.InvariantCulture), timeSpan.Message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void MissingHeader_FailsNamingFileRecordAndColumn_WithoutRowNumber()
    {
        var logger = CreateLogger();

        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse("Id\n1", (headers, values) => values[headers["Name"]], "items.csv"));

        var headerError = Format(SdpMessages.Composite.CsvHeaderNotFound, "Name");
        Assert.Equal(Format(SdpMessages.Composite.CsvHeaderError, "[items.csv] ", "String", headerError), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void MissingHeader_WithSource_NamesTheWorkbookAndSheetLikeTheExtractor()
    {
        var logger = CreateLogger();
        var source = new CsvSource("Rpg", "Items");

        var ex = Assert.Throws<InvalidOperationException>(() => CsvLoader.Parse("Id\n1", (headers, values) => values[headers["Name"]], "Rpg.Items.csv", null, source));

        var headerError = Format(SdpMessages.Composite.CsvHeaderNotFound, "Name");
        Assert.Equal(Format(SdpMessages.Composite.CsvHeaderErrorWithSource, "Rpg", "Items", "String", headerError), ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void MapperNotSupported_IsNotSupportedException()
    {
        var logger = CreateLogger();

        var ex = CsvMapperHelper.MapperNotSupported("Test.Foo");

        Assert.IsType<NotSupportedException>(ex);
        Assert.Equal(Format(SdpMessages.Composite.MapperNotSupported, "Test.Foo"), ex.Message);
        Assert.Empty(logger.Logs);
    }

    private static string Format(CompositeFormat format, params object[] args)
    {
        return string.Format(CultureInfo.CurrentCulture, format, args);
    }

    private TestOutputLogger<CsvMapperHelperTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<CsvMapperHelperTests>() is not TestOutputLogger<CsvMapperHelperTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
