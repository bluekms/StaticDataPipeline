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
    public void FirstErrorInsideArrayOrNestedRecord_IsTheOnlyOneReportedForThatParameter()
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

        AssertErrorsNameInOrder(result, "'modA'", "'powerA'");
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
