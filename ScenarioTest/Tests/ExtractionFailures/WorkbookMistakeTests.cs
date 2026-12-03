using ScenarioTest.Support;

namespace ScenarioTest.Tests.ExtractionFailures;

[Collection(CliCollectionDefinition.Name)]
public class WorkbookMistakeTests
{
    [Fact]
    public void ElementsSheetRenamedToSingular_FailsNamingMissingSheetAndSheetsInWorkbook()
    {
        using var workspace = new ScenarioWorkspace();
        workspace.UseBroken("Science/Elements/ElementsSheetRenamed");

        var result = workspace.RunScience();

        ExtractionAssert.FailsWith(
            result,
            "Sheet 'Elements' not found in workbook 'Science'. Sheets in the workbook: Element");
        ExtractionAssert.HasNoStackTrace(result);
        Assert.False(File.Exists(Path.Combine(workspace.CsvScience, "Science.Elements.csv")));
    }

    [Fact]
    public void StartCellBelowLastRowOfSheet_FailsNamingSheetAndStartCell()
    {
        using var workspace = new ScenarioWorkspace();

        var result = workspace.RunScience("-s", "B999");

        ExtractionAssert.FailsWith(
            result,
            "Sheet 'Elements' of workbook 'Science' (record ",
            "The sheet ends before the row of start cell B999.");
        ExtractionAssert.HasNoStackTrace(result);
    }

    [Fact]
    public void MissingRecordPath_FailsWithMessageOnly()
    {
        using var workspace = new ScenarioWorkspace();
        var missing = Path.Combine(workspace.Root, "nowhere");

        var result = workspace.RunExtractor("-r", missing, "-e", workspace.ExcelScience, "-o", workspace.CsvScience);

        ExtractionAssert.FailsWith(result, "Path given to --record-path not found: " + missing);
        Assert.Single(result.Errors);
        ExtractionAssert.HasNoStackTrace(result);
    }

    [Fact]
    public void RecordPathWithoutStaticDataRecord_FailsNamingPath_WithoutStackTrace()
    {
        using var workspace = new ScenarioWorkspace();
        var emptyRecords = Path.Combine(workspace.Root, "empty-records");
        Directory.CreateDirectory(emptyRecords);
        File.WriteAllText(Path.Combine(emptyRecords, "Nothing.cs"), "namespace Nothing;");

        var result = workspace.RunExtractor("-r", emptyRecords, "-e", workspace.ExcelScience, "-o", workspace.CsvScience);

        ExtractionAssert.FailsWith(result, "No record with [StaticDataRecord] found in '" + Path.GetFullPath(emptyRecords) + "'");
        Assert.Single(result.Errors);
        ExtractionAssert.HasNoStackTrace(result);
    }

    [Fact]
    public void WorkbookLockedWithoutSharing_FailsNamingFile_WithoutStackTrace()
    {
        // 다른 프로세스가 쥔 파일을 열지 못하는 것은 Windows 의 공유 잠금에서만 재현된다.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var workspace = new ScenarioWorkspace();
        using var locked = new FileStream(workspace.WorkbookPath("Science"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var result = workspace.RunScience();

        ExtractionAssert.FailsWith(result, "File 'Science.xlsx' is in use by another program and cannot be read.");
        ExtractionAssert.HasNoStackTrace(result);
    }

    [Fact]
    public void ScienceWorkbookMissingFromFolder_FailsNamingWorkbook_WithoutCsv()
    {
        using var workspace = new ScenarioWorkspace();
        File.Delete(workspace.WorkbookPath("Science"));

        var result = workspace.RunScience();

        ExtractionAssert.FailsWith(result, "Workbook 'Science' not found.");
        ExtractionAssert.HasNoStackTrace(result);
        Assert.False(File.Exists(Path.Combine(workspace.CsvScience, "Science.Elements.csv")));
    }

    [Fact]
    public void ScienceWorkbookFileNameInLowerCase_FailsNamingTheFileAndCaseRule_WithoutCsv()
    {
        using var workspace = new ScenarioWorkspace();
        var workbookPath = workspace.WorkbookPath("Science");
        var lowerCasePath = Path.Combine(Path.GetDirectoryName(workbookPath)!, "science.xlsx");
        File.Move(workbookPath, lowerCasePath);

        var result = workspace.RunScience();

        var expected = "Workbook name case does not match. Record workbook: 'Science', file: 'science.xlsx'. "
            + "Workbook names are case-sensitive.";
        ExtractionAssert.FailsWith(result, expected);
        ExtractionAssert.HasNoStackTrace(result);
        Assert.False(File.Exists(Path.Combine(workspace.CsvScience, "Science.Elements.csv")));
        Assert.False(File.Exists(Path.Combine(workspace.CsvScience, "science.Elements.csv")));
    }

    [Fact]
    public void SchoolWorkbookFileNameInLowerCase_IsReportedOnceForAllRecordsReadingIt()
    {
        using var workspace = new ScenarioWorkspace();
        var workbookPath = workspace.WorkbookPath("School");
        var lowerCasePath = Path.Combine(Path.GetDirectoryName(workbookPath)!, "school.xlsx");
        File.Move(workbookPath, lowerCasePath);

        var result = workspace.RunSchool();

        var expected = "Workbook name case does not match. Record workbook: 'School', file: 'school.xlsx'. "
            + "Workbook names are case-sensitive.";
        ExtractionAssert.FailsWith(result, expected);
        Assert.Single(result.ErrorsWithoutSummary);
        ExtractionAssert.HasNoStackTrace(result);
    }

    [Fact]
    public void ExcelFolderEmptied_FailsNamingEachMissingWorkbookOnce()
    {
        using var workspace = new ScenarioWorkspace();
        foreach (var file in Directory.GetFiles(workspace.ExcelSchool))
        {
            File.Delete(file);
        }

        var result = workspace.RunSchool();

        ExtractionAssert.FailsWith(result, "Workbook 'School' not found.", "Workbook 'Library' not found.");
        Assert.Equal(2, result.ErrorsWithoutSummary.Count);
        ExtractionAssert.HasNoStackTrace(result);
    }

    [Fact]
    public void ItemsSheetHidden_FailsWithSingleErrorAndNoWarning()
    {
        using var workspace = new ScenarioWorkspace();
        workspace.UseBroken("Rpg/Items/ItemsSheetHidden");

        var result = workspace.RunRpg();

        ExtractionAssert.FailsWith(result, "Sheet 'Items' of workbook 'Rpg'", "The sheet is hidden.");
        Assert.Single(result.ErrorsWithoutSummary);
        Assert.Empty(result.Warnings);
        Assert.False(File.Exists(Path.Combine(workspace.CsvRpg, "Rpg.Items.csv")));
    }

    [Fact]
    public void ItemPricesComputedByFormulaInTwelveRows_FailsListingTenAddressesAndCount()
    {
        using var workspace = new ScenarioWorkspace();
        workspace.UseBroken("Rpg/Items/ItemPricesByFormula");

        var result = workspace.RunRpg();

        ExtractionAssert.FailsWith(result, "Sheet 'Items' of workbook 'Rpg'", " have formulas (12 cells in total).");
        var error = Assert.Single(result.Errors, x => x.Contains(" have formulas (", StringComparison.Ordinal));
        var start = error.IndexOf("): Cells ", StringComparison.Ordinal) + "): Cells ".Length;
        var end = error.IndexOf(" have formulas (12 cells in total)", StringComparison.Ordinal);
        Assert.True(end > start, error);
        var addresses = error[start..end];
        Assert.Equal(10, addresses.Split(',').Length);
    }
}
