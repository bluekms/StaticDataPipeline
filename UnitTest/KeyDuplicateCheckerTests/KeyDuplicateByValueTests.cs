using System.Collections.Immutable;
using ExcelColumnExtractor.Aggregator;
using ExcelColumnExtractor.Checkers;
using ExcelColumnExtractor.Exceptions;
using ExcelColumnExtractor.Mappings;
using ExcelColumnExtractor.Writers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.KeyDuplicateCheckerTests;

// 추출기와 LoadAsync 가 같은 두 행을 두고 키 중복을 똑같이 판정하는지 본다.
public partial class KeyDuplicateByValueTests(ITestOutputHelper testOutputHelper)
{
    // language=C#
    private const string Source = """
        public enum Grade { A, B, C = 1 }

        public sealed partial record WrappedId(int Value);

        public sealed partial record OuterId(WrappedId Inner);

        public sealed partial record Position(int X, Grade Y);

        public sealed partial record Tagged(int X, [Length(2)] ImmutableArray<int> Ys);

        [StaticDataRecord("ByValue", "Tagged")]
        public sealed partial record TaggedKeyRecord([Key] Tagged Id, string Name);

        [StaticDataRecord("ByValue", "Int")]
        public sealed partial record IntKeyRecord([Key] int Id, string Name);

        [StaticDataRecord("ByValue", "Double")]
        public sealed partial record DoubleKeyRecord([Key] double Id, string Name);

        [StaticDataRecord("ByValue", "Decimal")]
        public sealed partial record DecimalKeyRecord([Key] decimal Id, string Name);

        [StaticDataRecord("ByValue", "String")]
        public sealed partial record StringKeyRecord([Key] string Id, string Name);

        [StaticDataRecord("ByValue", "Enum")]
        public sealed partial record EnumKeyRecord([Key] Grade Id, string Name);

        [StaticDataRecord("ByValue", "Bool")]
        public sealed partial record BoolKeyRecord([Key] bool Id, string Name);

        [StaticDataRecord("ByValue", "DateTime")]
        public sealed partial record DateTimeKeyRecord([Key][DateTimeFormat("yyyy-M-d")] DateTime Id, string Name);

        [StaticDataRecord("ByValue", "DateTimeOffset")]
        public sealed partial record DateTimeOffsetKeyRecord(
            [Key][DateTimeFormat("yyyy-MM-dd HH:mm zzz")] DateTimeOffset Id,
            string Name);

        [StaticDataRecord("ByValue", "TimeSpan")]
        public sealed partial record TimeSpanKeyRecord([Key][TimeSpanFormat("%h\\:%m")] TimeSpan Id, string Name);

        [StaticDataRecord("ByValue", "Guid")]
        public sealed partial record GuidKeyRecord([Key] Guid Id, string Name);

        [StaticDataRecord("ByValue", "Wrapped")]
        public sealed partial record WrappedKeyRecord([Key] WrappedId Id, string Name);

        [StaticDataRecord("ByValue", "Outer")]
        public sealed partial record OuterKeyRecord([Key] OuterId Id, string Name);

        [StaticDataRecord("ByValue", "Position")]
        public sealed partial record PositionKeyRecord([Key] Position Id, string Name);
        """;

    // language=C#
    private const string ItemRecordSource = """
        using Sdp.Attributes;

        namespace KeyDuplicateByValue;

        [StaticDataRecord("Book", "Items")]
        public sealed record ItemRecord([Key] int Id, string Name);
        """;

    public enum Grade
    {
        A,
        B,
        C = B,
    }

    public sealed partial record WrappedId(int Value);

    public sealed partial record OuterId(WrappedId Inner);

    public sealed partial record Position(int X, Grade Y);

    [StaticDataRecord("ByValue", "Int")]
    public sealed partial record IntKeyRecord([Key] int Id, string Name);

    [StaticDataRecord("ByValue", "Double")]
    public sealed partial record DoubleKeyRecord([Key] double Id, string Name);

    [StaticDataRecord("ByValue", "Decimal")]
    public sealed partial record DecimalKeyRecord([Key] decimal Id, string Name);

    [StaticDataRecord("ByValue", "String")]
    public sealed partial record StringKeyRecord([Key] string Id, string Name);

    [StaticDataRecord("ByValue", "Enum")]
    public sealed partial record EnumKeyRecord([Key] Grade Id, string Name);

    [StaticDataRecord("ByValue", "Bool")]
    public sealed partial record BoolKeyRecord([Key] bool Id, string Name);

    [StaticDataRecord("ByValue", "DateTime")]
    public sealed partial record DateTimeKeyRecord([Key][DateTimeFormat("yyyy-M-d")] DateTime Id, string Name);

    [StaticDataRecord("ByValue", "DateTimeOffset")]
    public sealed partial record DateTimeOffsetKeyRecord(
        [Key][DateTimeFormat("yyyy-MM-dd HH:mm zzz")] DateTimeOffset Id,
        string Name);

    [StaticDataRecord("ByValue", "TimeSpan")]
    public sealed partial record TimeSpanKeyRecord([Key][TimeSpanFormat("%h\\:%m")] TimeSpan Id, string Name);

    [StaticDataRecord("ByValue", "Guid")]
    public sealed partial record GuidKeyRecord([Key] Guid Id, string Name);

    [StaticDataRecord("ByValue", "Wrapped")]
    public sealed partial record WrappedKeyRecord([Key] WrappedId Id, string Name);

    [StaticDataRecord("ByValue", "Outer")]
    public sealed partial record OuterKeyRecord([Key] OuterId Id, string Name);

    [StaticDataRecord("ByValue", "Position")]
    public sealed partial record PositionKeyRecord([Key] Position Id, string Name);

    public partial class IntTable(ImmutableArray<IntKeyRecord> records)
        : StaticDataTable<IntKeyRecord>(records);

    public partial class DoubleTable(ImmutableArray<DoubleKeyRecord> records)
        : StaticDataTable<DoubleKeyRecord>(records);

    public partial class DecimalTable(ImmutableArray<DecimalKeyRecord> records)
        : StaticDataTable<DecimalKeyRecord>(records);

    public partial class StringTable(ImmutableArray<StringKeyRecord> records)
        : StaticDataTable<StringKeyRecord>(records);

    public partial class EnumTable(ImmutableArray<EnumKeyRecord> records)
        : StaticDataTable<EnumKeyRecord>(records);

    public partial class BoolTable(ImmutableArray<BoolKeyRecord> records)
        : StaticDataTable<BoolKeyRecord>(records);

    public partial class DateTimeTable(ImmutableArray<DateTimeKeyRecord> records)
        : StaticDataTable<DateTimeKeyRecord>(records);

    public partial class DateTimeOffsetTable(ImmutableArray<DateTimeOffsetKeyRecord> records)
        : StaticDataTable<DateTimeOffsetKeyRecord>(records);

    public partial class TimeSpanTable(ImmutableArray<TimeSpanKeyRecord> records)
        : StaticDataTable<TimeSpanKeyRecord>(records);

    public partial class GuidTable(ImmutableArray<GuidKeyRecord> records)
        : StaticDataTable<GuidKeyRecord>(records);

    public partial class WrappedTable(ImmutableArray<WrappedKeyRecord> records)
        : StaticDataTable<WrappedKeyRecord>(records);

    public partial class OuterTable(ImmutableArray<OuterKeyRecord> records)
        : StaticDataTable<OuterKeyRecord>(records);

    public partial class PositionTable(ImmutableArray<PositionKeyRecord> records)
        : StaticDataTable<PositionKeyRecord>(records);

    public partial class IntStaticData(ILogger logger)
        : StaticDataManager<IntStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(IntTable Table);
    }

    public partial class DoubleStaticData(ILogger logger)
        : StaticDataManager<DoubleStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(DoubleTable Table);
    }

    public partial class DecimalStaticData(ILogger logger)
        : StaticDataManager<DecimalStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(DecimalTable Table);
    }

    public partial class StringStaticData(ILogger logger)
        : StaticDataManager<StringStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(StringTable Table);
    }

    public partial class EnumStaticData(ILogger logger)
        : StaticDataManager<EnumStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(EnumTable Table);
    }

    public partial class BoolStaticData(ILogger logger)
        : StaticDataManager<BoolStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(BoolTable Table);
    }

    public partial class DateTimeStaticData(ILogger logger)
        : StaticDataManager<DateTimeStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(DateTimeTable Table);
    }

    public partial class DateTimeOffsetStaticData(ILogger logger)
        : StaticDataManager<DateTimeOffsetStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(DateTimeOffsetTable Table);
    }

    public partial class TimeSpanStaticData(ILogger logger)
        : StaticDataManager<TimeSpanStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(TimeSpanTable Table);
    }

    public partial class GuidStaticData(ILogger logger)
        : StaticDataManager<GuidStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(GuidTable Table);
    }

    public partial class WrappedStaticData(ILogger logger)
        : StaticDataManager<WrappedStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(WrappedTable Table);
    }

    public partial class OuterStaticData(ILogger logger)
        : StaticDataManager<OuterStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(OuterTable Table);
    }

    public partial class PositionStaticData(ILogger logger)
        : StaticDataManager<PositionStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(PositionTable Table);
    }

    [Theory]
    [InlineData("Int", "Id", "1", "2", false)]
    [InlineData("Int", "Id", "1", "01", true)]
    [InlineData("Int", "Id", "1", "+1", true)]
    [InlineData("Int", "Id", "1", " 1", true)]
    [InlineData("Int", "Id", "1", "1 ", true)]
    [InlineData("Int", "Id", "0", "-0", true)]
    [InlineData("Double", "Id", "1", "1.0", true)]
    [InlineData("Double", "Id", "1", "1e0", true)]
    [InlineData("Double", "Id", "1000", "1,000", true)]
    [InlineData("Double", "Id", "0", "-0", true)]
    [InlineData("Double", "Id", "NaN", "NaN", true)]
    [InlineData("Double", "Id", "0.1", "0.10", true)]
    [InlineData("Double", "Id", "1", "1.5", false)]
    [InlineData("Decimal", "Id", "1.0", "1.00", true)]
    [InlineData("Decimal", "Id", "1", "1.5", false)]
    [InlineData("String", "Id", "abc", "abc", true)]
    [InlineData("String", "Id", "abc", "ABC", false)]
    [InlineData("String", "Id", "abc", " abc", false)]
    [InlineData("String", "Id", "abc", "abc ", false)]
    [InlineData("String", "Id", "1", "01", false)]
    [InlineData("Enum", "Id", "A", "B", false)]
    [InlineData("Enum", "Id", "B", "1", true)]
    [InlineData("Enum", "Id", "B", "01", true)]
    [InlineData("Enum", "Id", "1", "01", true)]
    [InlineData("Enum", "Id", "B", "C", true)]
    [InlineData("Enum", "Id", "A", "7", false)]
    [InlineData("Enum", "Id", "7", "07", true)]
    [InlineData("Bool", "Id", "true", "false", false)]
    [InlineData("Bool", "Id", "true", "TRUE", true)]
    [InlineData("Bool", "Id", "true", " true ", true)]
    [InlineData("DateTime", "Id", "2026-1-2", "2026-01-02", true)]
    [InlineData("DateTime", "Id", "2026-1-2", "2026-1-3", false)]
    [InlineData("DateTimeOffset", "Id", "2026-01-02 09:00 +09:00", "2026-01-02 00:00 +00:00", true)]
    [InlineData("DateTimeOffset", "Id", "2026-01-02 09:00 +09:00", "2026-01-02 09:00 +00:00", false)]
    [InlineData("TimeSpan", "Id", "1:5", "01:05", true)]
    [InlineData("TimeSpan", "Id", "1:5", "1:6", false)]
    [InlineData("Guid", "Id", "0f8fad5b-d9cb-469f-a165-70867728950e", "0F8FAD5B-D9CB-469F-A165-70867728950E", true)]
    [InlineData("Guid", "Id", "0f8fad5b-d9cb-469f-a165-70867728950e", "{0f8fad5b-d9cb-469f-a165-70867728950e}", true)]
    [InlineData("Guid", "Id", "0f8fad5b-d9cb-469f-a165-70867728950e", "0f8fad5bd9cb469fa16570867728950e", true)]
    [InlineData("Guid", "Id", "0f8fad5b-d9cb-469f-a165-70867728950e", "1f8fad5b-d9cb-469f-a165-70867728950e", false)]
    [InlineData("Wrapped", "Id", "1", "01", true)]
    [InlineData("Wrapped", "Id.Value", "1", "01", true)]
    [InlineData("Wrapped", "Id", "1", "2", false)]
    [InlineData("Outer", "Id.Inner", "1", "01", true)]
    [InlineData("Outer", "Id.Inner", "1", "2", false)]
    [InlineData("Position", "Id.X|Id.Y", "1|B", "01|B", true)]
    [InlineData("Position", "Id.X|Id.Y", "1|B", "1|C", true)]
    [InlineData("Position", "Id.X|Id.Y", "1|A", "1|B", false)]
    [InlineData("Position", "Id.X|Id.Y", "1|B", "2|B", false)]
    public async Task ExtractorAndLoad_AgreeOnKeyDuplicate(
        string sheet,
        string keyHeaders,
        string firstKey,
        string secondKey,
        bool isDuplicate)
    {
        using var dir = new CsvTestDirectory();
        var map = BuildMap(sheet, keyHeaders.Split('|'), [firstKey.Split('|'), secondKey.Split('|')]);

        var extractionError = Record.Exception(() => Extract(map));
        CsvWriter.Write(dir.Path, map);
        var loadError = await Record.ExceptionAsync(() => LoadAsync(sheet, dir.Path));

        testOutputHelper.WriteLine("추출기: " + (extractionError?.Message ?? "통과"));
        testOutputHelper.WriteLine("로드: " + (loadError?.InnerException?.Message ?? loadError?.Message ?? "통과"));

        Assert.Equal(isDuplicate, loadError is AggregateException);
        Assert.Equal(isDuplicate, extractionError is ExtractionException);
    }

    [Theory]
    [InlineData("1|2|3", "1|2|3", true)]
    [InlineData("1|2|3", "01|2|3", false)]
    [InlineData("1|2|3", "1|2|4", false)]
    public void KeyContainingCollection_IsComparedByCellText(string firstKey, string secondKey, bool isDuplicate)
    {
        var map = BuildMap("Tagged", ["Id.X", "Id.Ys[0]", "Id.Ys[1]"], [firstKey.Split('|'), secondKey.Split('|')]);

        var extractionError = Record.Exception(() => Extract(map));

        Assert.Equal(isDuplicate, extractionError is ExtractionException);
    }

    [Theory]
    [InlineData("Int", "Id", "1", "01", "'Id' 키 컬럼의 '1', '01' 값이 2행과 3행에 중복되어 있습니다.")]
    [InlineData("Int", "Id", "1", "1", "'Id' 키 컬럼의 '1' 값이 2행과 3행에 중복되어 있습니다.")]
    [InlineData("Enum", "Id", "B", "1", "'Id' 키 컬럼의 'B', '1' 값이 2행과 3행에 중복되어 있습니다.")]
    [InlineData("Position", "Id.X|Id.Y", "1|B", "01|B", "'Id.X', 'Id.Y' 키 컬럼의 ('1', 'B'), ('01', 'B') 값이 2행과 3행에 중복되어 있습니다.")]
    [InlineData("Position", "Id.X|Id.Y", "1|B", "1|B", "'Id.X', 'Id.Y' 키 컬럼의 '1', 'B' 값이 2행과 3행에 중복되어 있습니다.")]
    public void DuplicateMessage_ShowsCellTextOfBothRows(
        string sheet,
        string keyHeaders,
        string firstKey,
        string secondKey,
        string expected)
    {
        using var culture = new KoreanUiCulture();
        var map = BuildMap(sheet, keyHeaders.Split('|'), [firstKey.Split('|'), secondKey.Split('|')]);

        var exception = Assert.Throws<ExtractionException>(() => Extract(map));

        Assert.Equal(expected, Assert.Single(exception.Failures).Cause.Message);
    }

    [Fact]
    public void Program_SameKeyValueInDifferentText_FailsWithoutWritingCsv()
    {
        using var culture = new KoreanUiCulture();
        using var recordDirectory = new CsvTestDirectory();
        using var excelDirectory = new CsvTestDirectory();
        using var outputDirectory = new CsvTestDirectory();
        recordDirectory.Write("ItemRecord.cs", ItemRecordSource);
        List<string[]> grid = [["Id", "Name"], ["1", "Sword"], ["2", "Shield"], ["01", "Bow"]];
        MinimalXlsxWriter.Write(Path.Combine(excelDirectory.Path, "Book.xlsx"), "Items", grid);
        var options = new ExcelColumnExtractor.ProgramOptions
        {
            RecordCsPath = recordDirectory.Path,
            ExcelPath = excelDirectory.Path,
            OutputPath = outputDirectory.Path,
        };
        var programLogger = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning)
            .CreateLogger<ExcelColumnExtractor.Program>();

        var exception = Assert.Throws<ExtractionException>(() => ExcelColumnExtractor.Program.Run(options, programLogger));

        var cause = Assert.Single(exception.Failures).Cause;
        Assert.Equal("'Id' 키 컬럼의 '1', '01' 값이 2행과 4행에 중복되어 있습니다.", cause.Message);
        Assert.Empty(Directory.GetFiles(outputDirectory.Path));
    }

    private static Task LoadAsync(string sheet, string csvPath)
    {
        var logger = NullLogger.Instance;

        return sheet switch
        {
            "Int" => new IntStaticData(logger).LoadAsync(csvPath),
            "Double" => new DoubleStaticData(logger).LoadAsync(csvPath),
            "Decimal" => new DecimalStaticData(logger).LoadAsync(csvPath),
            "String" => new StringStaticData(logger).LoadAsync(csvPath),
            "Enum" => new EnumStaticData(logger).LoadAsync(csvPath),
            "Bool" => new BoolStaticData(logger).LoadAsync(csvPath),
            "DateTime" => new DateTimeStaticData(logger).LoadAsync(csvPath),
            "DateTimeOffset" => new DateTimeOffsetStaticData(logger).LoadAsync(csvPath),
            "TimeSpan" => new TimeSpanStaticData(logger).LoadAsync(csvPath),
            "Guid" => new GuidStaticData(logger).LoadAsync(csvPath),
            "Wrapped" => new WrappedStaticData(logger).LoadAsync(csvPath),
            "Outer" => new OuterStaticData(logger).LoadAsync(csvPath),
            "Position" => new PositionStaticData(logger).LoadAsync(csvPath),
            _ => throw new ArgumentException("테스트가 모르는 시트입니다: " + sheet),
        };
    }

    private void Extract(ExtractedTableMap map)
    {
        var programLogger = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning)
            .CreateLogger<ExcelColumnExtractor.Program>();

        DataBodyChecker.Check(Catalogs, map, programLogger);
        KeyDuplicateChecker.Check(Catalogs, map, programLogger);
    }

    private static readonly MetadataCatalogs Catalogs =
        new(SimpleCordParser.Parse(Source, NullLogger.Instance).RecordSchemaCatalog);

    private static ExtractedTableMap BuildMap(string sheet, string[] keyHeaders, string[][] keys)
    {
        var recordSchema = Catalogs.RecordSchemaCatalog.StaticDataRecordSchemata
            .Single(x => x.GetAttributeValue<StaticDataRecordAttribute, string>(1) == sheet);
        string[] headers = [.. keyHeaders, "Name"];
        var rows = keys
            .Select((key, rowIndex) => new BodyColumnAggregator.ExtractedRow(ToCells(headers, [.. key, "n"], rowIndex + 2)))
            .ToList();

        return new(new Dictionary<RecordSchema, BodyColumnAggregator.ExtractedTable>
        {
            [recordSchema] = new(headers, rows),
        });
    }

    private static List<CellData> ToCells(string[] headers, string[] values, int sheetRow)
    {
        return values
            .Select((value, columnIndex) => new CellData($"{(char)('A' + columnIndex)}{sheetRow}", value, headers[columnIndex]))
            .ToList();
    }
}
