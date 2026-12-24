using ExcelColumnExtractor;
using ExcelColumnExtractor.Exceptions;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.BodyColumnAggregatorTests;

public class AllErrorsReportedTests(ITestOutputHelper testOutputHelper)
{
    // language=C#
    private const string ItemSource = """
        using System.Collections.Immutable;
        using Sdp.Attributes;

        namespace Game;

        public sealed record Stat(int Power, int Speed);

        [StaticDataRecord("Items", "Items")]
        public sealed record ItemRecord(
            [Key] int Id,
            ImmutableArray<int> Mods,
            Stat Stat,
            [Range(0, 100)] int Price,
            [GreaterThan(nameof(Price))] int MaxPrice);
        """;

    // language=C#
    private const string MonsterSource = """
        using Sdp.Attributes;

        namespace Game;

        [StaticDataRecord("Monsters", "Monsters")]
        public sealed record MonsterRecord([Key] int Id, string Name, int Hp);
        """;

    // language=C#
    private const string UnitSource = """
        using System.Collections.Frozen;
        using System.Collections.Immutable;
        using Sdp.Attributes;

        namespace Game;

        public sealed record Stat(int Power, int Speed);

        public sealed record Grade(int Value);

        public sealed record Slot([Key] int Index, int Count);

        [StaticDataRecord("Units", "Units")]
        public sealed record UnitRecord(
            [Key] int Id,
            [Length(2)] ImmutableArray<Stat> Stats,
            [Length(3)] FrozenSet<int> Tiers,
            [SingleColumnCollection(",")] ImmutableArray<int> Costs,
            [Length(2)] FrozenDictionary<int, Slot> Slots,
            Grade Grade,
            int Hp);
        """;

    // language=C#
    private const string SeasonSource = """
        using System.Collections.Immutable;
        using Sdp.Attributes;

        namespace Game;

        public sealed record Span(int Min, [GreaterThan(nameof(Min))] int Max);

        [StaticDataRecord("Seasons", "Seasons")]
        [Interval(nameof(Begin), nameof(End), GroupBy = nameof(Group))]
        public sealed record SeasonRecord(
            [Key] int Id,
            int Group,
            int Begin,
            int End,
            [Length(2)] ImmutableArray<Span> Spans,
            int Low,
            [GreaterThan(nameof(Low))] int Mid,
            [GreaterThan(nameof(Low))] int High);
        """;

    private static readonly string[] UnitHeaders =
    [
        "Id",
        "Stats[0].Power",
        "Stats[0].Speed",
        "Stats[1].Power",
        "Stats[1].Speed",
        "Tiers[0]",
        "Tiers[1]",
        "Tiers[2]",
        "Costs",
        "Slots[0].Index",
        "Slots[0].Count",
        "Slots[1].Index",
        "Slots[1].Count",
        "Grade",
        "Hp",
    ];

    private static readonly string[] SeasonHeaders =
    [
        "Id",
        "Group",
        "Begin",
        "End",
        "Spans[0].Min",
        "Spans[0].Max",
        "Spans[1].Min",
        "Spans[1].Max",
        "Low",
        "Mid",
        "High",
    ];

    private static readonly string[] ItemHeaders = ["Id", "Mods[0]", "Mods[1]", "Stat.Power", "Stat.Speed", "Price", "MaxPrice"];

    [Fact]
    public void CellErrorsInSeveralRowsAndColumns_AreAllReportedInRowThenColumnOrder()
    {
        var result = Run(
            [ItemSource],
            new Sheet(
                "Items",
                "Items",
                ItemHeaders,
                [
                    ["1", "modA", "2", "3", "4", "5", "6"],
                    ["2", "1", "2", "powerB", "4", "priceB", "6"],
                    ["3", "1", "2", "3", "4", "500", "maxC"],
                    ["4", "1", "2", "3", "4", "5", "6"],
                ]));

        AssertErrorsNameInOrder(result, "'modA'", "'powerB'", "'priceB'", "'500'", "'maxC'");
        Assert.Equal(5, result.Exception.Failures.Count);
        Assert.Equal(0, result.CsvFileCount);
    }

    [Fact]
    public void ErrorsInsideArrayAndNestedRecord_AreAllReported()
    {
        var result = Run(
            [ItemSource],
            new Sheet(
                "Items",
                "Items",
                ItemHeaders,
                [
                    ["1", "modA", "modB", "powerA", "speedA", "5", "6"],
                ]));

        AssertErrorsNameInOrder(result, "'modA'", "'modB'", "'powerA'", "'speedA'");
    }

    [Fact]
    public void ErrorsInsideEveryKindOfCollection_AreAllReportedInCellOrder()
    {
        var result = Run(
            [UnitSource],
            new Sheet(
                "Units",
                "Units",
                UnitHeaders,
                [
                    ["1", "powerA", "2", "3", "speedB", "tierA", "5", "6", "1,costA,costB", "indexA", "1", "2", "countB", "gradeA", "hpA"],
                    ["2", "1", "2", "3", "4", "5", "6", "7", "1,2", "1", "1", "2", "2", "3", "10"],
                ]));

        AssertErrorsNameInOrder(
            result,
            "'powerA'",
            "'speedB'",
            "'tierA'",
            "'costA'",
            "'costB'",
            "'indexA'",
            "'countB'",
            "'gradeA'",
            "'hpA'");
    }

    [Fact]
    public void ElementWithUnreadableCell_IsLeftOutOfDuplicateCheck_AndOtherDuplicatesAreStillReported()
    {
        var result = Run(
            [UnitSource],
            new Sheet(
                "Units",
                "Units",
                UnitHeaders,
                [
                    ["1", "1", "2", "3", "4", "tierA", "5", "5", "1,2", "indexA", "1", "indexA", "2", "3", "hpA"],
                ]));

        AssertErrorsNameInOrder(result, "'tierA'", "'5'", "'indexA'", "'indexA'", "'hpA'");
        Assert.DoesNotContain("'tierA'", result.Errors[1], StringComparison.Ordinal);
    }

    [Fact]
    public void ComparisonViolationInOneElement_DoesNotHideErrorsOfLaterElements()
    {
        var result = Run(
            [SeasonSource],
            new Sheet(
                "Seasons",
                "Seasons",
                SeasonHeaders,
                [
                    ["1", "1", "0", "10", "9", "3", "minB", "5", "1", "2", "3"],
                    ["2", "1", "10", "20", "8", "4", "7", "6", "1", "2", "3"],
                ]));

        AssertErrorsNameInOrder(result, "F2", "'minB'", "F3", "H3");
    }

    [Fact]
    public void SeveralComparisonViolationsInOneRow_AreAllReported()
    {
        var result = Run(
            [SeasonSource],
            new Sheet(
                "Seasons",
                "Seasons",
                SeasonHeaders,
                [
                    ["1", "1", "0", "10", "1", "2", "3", "4", "50", "40", "30"],
                ]));

        AssertErrorsNameInOrder(result, "'40'", "'30'");
    }

    [Fact]
    public void IntervalViolationsInSeveralGroups_AreAllReported()
    {
        var result = Run(
            [SeasonSource],
            new Sheet(
                "Seasons",
                "Seasons",
                SeasonHeaders,
                [
                    ["1", "1", "0", "10", "1", "2", "3", "4", "1", "2", "3"],
                    ["2", "1", "5", "20", "1", "2", "3", "4", "1", "2", "3"],
                    ["3", "1", "20", "30", "1", "2", "3", "4", "1", "2", "3"],
                    ["4", "1", "25", "40", "1", "2", "3", "4", "1", "2", "3"],
                    ["5", "2", "0", "10", "1", "2", "3", "4", "1", "2", "3"],
                    ["6", "2", "7", "20", "1", "2", "3", "4", "1", "2", "3"],
                ]));

        Assert.Equal(3, result.Errors.Count);
        Assert.Contains("C3", result.Errors[0], StringComparison.Ordinal);
        Assert.Contains("C5", result.Errors[1], StringComparison.Ordinal);
        Assert.Contains("C7", result.Errors[2], StringComparison.Ordinal);
    }

    [Fact]
    public void RowWithUnreadableCell_IsLeftOutOfColumnComparison()
    {
        var result = Run(
            [ItemSource],
            new Sheet(
                "Items",
                "Items",
                ItemHeaders,
                [
                    ["1", "1", "2", "3", "4", "priceA", "6"],
                    ["2", "1", "2", "3", "4", "50", "40"],
                ]));

        AssertErrorsNameInOrder(result, "'priceA'", "'40'");
        Assert.Contains("'50'", result.Errors[1], StringComparison.Ordinal);
    }

    [Fact]
    public void HeaderErrorInOneSheet_DoesNotHideCellErrorsOfAnotherSheet()
    {
        var result = Run(
            [ItemSource, MonsterSource],
            new Sheet(
                "Monsters",
                "Monsters",
                ["Id", "Name", "Hp"],
                [
                    ["1", "Slime", "hpA"],
                    ["2", "Wolf", "hpB"],
                ]),
            new Sheet("Items", "Items", ["Id", "Mods[0]", "Stat.Power", "Stat.Speed", "Price"], [["idA", "1", "2", "3", "4"]]));

        AssertErrorsNameInOrder(result, "'MaxPrice'", "'hpA'", "'hpB'");
        Assert.Contains("'Items'", result.Errors[0], StringComparison.Ordinal);
        Assert.Equal(2, result.Exception.Failures.Select(x => x.RecordSchema).Distinct().Count());
    }

    [Fact]
    public void SeveralMissingHeaders_AreAllReportedInOneError()
    {
        using var koreanUiCulture = new KoreanUiCulture();
        var result = Run(
            [MonsterSource],
            new Sheet("Monsters", "Monsters", ["Id", "Title", "Health"], [["1", "Slime", "10"]]));

        var error = Assert.Single(result.Errors);
        var expectedLines = new[]
        {
            "'Monsters' Excel 파일의 'Monsters' 시트 (레코드 Game.MonsterRecord): 시트에 'Name' 헤더가 없습니다.",
            "시트에 'Hp' 헤더가 없습니다.",
            "헤더 행의 시작 셀: A1",
            "시트 헤더: { Id, Title, Health }",
            "레코드 헤더: { Id, Name, Hp }",
        };
        Assert.Equal(string.Join(Environment.NewLine, expectedLines), error);
    }

    [Fact]
    public void OneMissingHeader_IsReportedWithSheetAndRecordHeaders()
    {
        using var koreanUiCulture = new KoreanUiCulture();
        var result = Run(
            [MonsterSource],
            new Sheet("Monsters", "Monsters", ["Id", "Name", "Health"], [["1", "Slime", "10"]]));

        var error = Assert.Single(result.Errors);
        var expectedLines = new[]
        {
            "'Monsters' Excel 파일의 'Monsters' 시트 (레코드 Game.MonsterRecord): 시트에 'Hp' 헤더가 없습니다.",
            "헤더 행의 시작 셀: A1",
            "시트 헤더: { Id, Name, Health }",
            "레코드 헤더: { Id, Name, Hp }",
        };
        Assert.Equal(string.Join(Environment.NewLine, expectedLines), error);
    }

    [Fact]
    public void RowWithUnreadableKey_IsLeftOutOfDuplicateCheck_AndOtherDuplicatesAreStillReported()
    {
        var result = Run(
            [MonsterSource],
            new Sheet(
                "Monsters",
                "Monsters",
                ["Id", "Name", "Hp"],
                [
                    ["keyA", "Slime", "10"],
                    ["keyA", "Wolf", "10"],
                    ["7", "Bat", "hpC"],
                    ["7", "Rat", "10"],
                ]));

        AssertErrorsNameInOrder(result, "'keyA'", "'keyA'", "'hpC'", "'7'");
        Assert.DoesNotContain("'keyA'", result.Errors[3], StringComparison.Ordinal);
    }

    private static void AssertErrorsNameInOrder(RunResult result, params string[] expectedFragments)
    {
        Assert.Equal(expectedFragments.Length, result.Errors.Count);
        for (var i = 0; i < expectedFragments.Length; i++)
        {
            Assert.Contains(expectedFragments[i], result.Errors[i], StringComparison.Ordinal);
        }
    }

    private sealed record Sheet(string Workbook, string Name, string[] Headers, string[][] Rows);

    private sealed record RunResult(List<string> Errors, ExtractionException Exception, int CsvFileCount);

    private RunResult Run(string[] recordSources, params Sheet[] sheets)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<Program>() is not TestOutputLogger<Program> logger)
        {
            throw new InvalidOperationException("TestOutputLogger 를 만들지 못했다.");
        }

        using var recordDirectory = new CsvTestDirectory();
        using var excelDirectory = new CsvTestDirectory();
        using var outputDirectory = new CsvTestDirectory();
        for (var i = 0; i < recordSources.Length; i++)
        {
            recordDirectory.Write(FormattableString.Invariant($"Record{i}.cs"), recordSources[i]);
        }

        foreach (var sheet in sheets)
        {
            var grid = new[] { sheet.Headers }.Concat(sheet.Rows).ToList();
            MinimalXlsxWriter.Write(Path.Combine(excelDirectory.Path, sheet.Workbook + ".xlsx"), sheet.Name, grid);
        }

        var options = new ProgramOptions
        {
            RecordCsPath = recordDirectory.Path,
            ExcelPath = excelDirectory.Path,
            OutputPath = outputDirectory.Path,
        };
        var exception = Assert.Throws<ExtractionException>(() => Program.Run(options, logger));

        var errors = logger.Logs
            .Where(x => x.LogLevel == LogLevel.Error)
            .Select(x => x.Message)
            .ToList();

        return new(errors, exception, Directory.GetFiles(outputDirectory.Path).Length);
    }
}
