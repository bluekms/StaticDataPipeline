using System.Globalization;
using CLICommonLibrary;
using ExcelColumnExtractor;
using ExcelColumnExtractor.Scanners;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;
using ExtractorMessages = ExcelColumnExtractor.Resources.Messages;

namespace UnitTest.FolderUpdateCheckerTests;

public class ExtractorInputPathTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void Main_MissingRecordPath_ReportsOptionAndPath()
    {
        var logger = CreateLogger();
        using var directory = new CsvTestDirectory();
        var missing = Path.Combine(directory.Path, "Records");

        var options = new ProgramOptions
        {
            RecordCsPath = missing,
            ExcelPath = directory.Path,
            OutputPath = directory.Path,
        };
        var ex = Assert.Throws<CliInputException>(() => Program.Run(options, CreateProgramLogger()));

        var expected = string.Format(CultureInfo.CurrentCulture, ExtractorMessages.Composite.OptionPathNotExist, "record-path", Path.GetFullPath(missing));
        Assert.Equal(expected, ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Main_MissingRecordPath_ReturnsOne()
    {
        using var directory = new CsvTestDirectory();
        var missing = Path.Combine(directory.Path, "Records");

        var exitCode = Program.Main(["-r", missing, "-e", directory.Path, "-o", directory.Path]);

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public void Main_MissingExcelPath_ReportsOptionAndPath()
    {
        var logger = CreateLogger();
        using var directory = new CsvTestDirectory();
        var missing = Path.Combine(directory.Path, "Excelz");

        var options = new ProgramOptions
        {
            RecordCsPath = directory.Path,
            ExcelPath = missing,
            OutputPath = directory.Path,
        };
        var ex = Assert.Throws<CliInputException>(() => Program.Run(options, CreateProgramLogger()));

        var expected = string.Format(CultureInfo.CurrentCulture, ExtractorMessages.Composite.OptionPathNotExist, "excel-path", Path.GetFullPath(missing));
        Assert.Equal(expected, ex.Message);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Old.xls")]
    [InlineData("Macro.xlsm")]
    [InlineData("Table.csv")]
    [InlineData("NoExtension")]
    public void Main_ExcelPathIsFileOtherThanXlsx_ReportsThePath(string fileName)
    {
        using var directory = new CsvTestDirectory();
        directory.Write(fileName, string.Empty);
        var file = Path.Combine(directory.Path, fileName);

        var options = new ProgramOptions
        {
            RecordCsPath = directory.Path,
            ExcelPath = file,
            OutputPath = directory.Path,
        };
        var ex = Assert.Throws<CliInputException>(() => Program.Run(options, CreateProgramLogger()));

        var fullPath = Path.GetFullPath(file);
        var expected = string.Format(CultureInfo.CurrentCulture, ExtractorMessages.Composite.ExcelFileMustBeXlsx, fullPath);
        Assert.Equal(expected, ex.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SheetNameScanner_XlsxFileWithoutZipContent_ReportsTheFileName(bool passFolder)
    {
        using var directory = new CsvTestDirectory();
        directory.Write("Renamed.xlsx", "not a zip");
        var excelPath = passFolder ? directory.Path : Path.Combine(directory.Path, "Renamed.xlsx");

        var logger = CreateProgramLogger();

        var ex = Assert.Throws<CliInputException>(() => SheetNameScanner.Scan(excelPath, logger));

        var expected = string.Format(CultureInfo.CurrentCulture, ExtractorMessages.Composite.ExcelFileContentNotXlsx, "Renamed.xlsx");
        Assert.Equal(expected, ex.Message);
    }

    [Theory]
    [InlineData("School.xlsx", true)]
    [InlineData("School.XLSX", true)]
    [InlineData("School.Xlsx", true)]
    [InlineData("School.xls", false)]
    [InlineData("School.xlsm", false)]
    [InlineData("School.xlsx.bak", false)]
    [InlineData("xlsx", false)]
    public void SheetNameScanner_HasXlsxExtension_IgnoresCase(string fileName, bool expected)
    {
        Assert.Equal(expected, SheetNameScanner.HasXlsxExtension(fileName));
    }

    [Fact]
    public void FolderStateScanner_FilePath_TracksThatFileOnly()
    {
        var logger = CreateLogger();
        using var directory = new CsvTestDirectory();
        directory.Write("A.cs", "// a");
        directory.Write("B.cs", "// b");

        var state = FolderStateScanner.Scan(Path.Combine(directory.Path, "A.cs"), ".cs");

        var fileName = Assert.Single(state.FileStates.Keys);
        Assert.Equal("A.cs", fileName);
        Assert.Empty(logger.Logs);
    }

    private ILogger<Program> CreateProgramLogger()
        => new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning).CreateLogger<Program>();

    private TestOutputLogger<ExtractorInputPathTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ExtractorInputPathTests>() is not TestOutputLogger<ExtractorInputPathTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
