using ScenarioTest.Support;

namespace ScenarioTest.Tests.ExtractionFailures;

[Collection(CliCollectionDefinition.Name)]
public class HeaderMistakeTests
{
    [Theory]
    [InlineData("School/Students/PhoneHeaderLowercase", "Record header: 'Phone', sheet header: 'phone'")]
    [InlineData("Rpg/Items/TagsFirstColumnDeleted", "Header 'Tags[0]' not found in the sheet.")]
    [InlineData("Rpg/Items/TagsMiddleColumnDeleted", "Numbered headers for 'Tags' must run contiguously from [0]")]
    [InlineData("School/Grades/GradesBothStudentIdForms", "Both 'StudentId' and 'StudentId.Value' exist")]
    [InlineData("Rpg/Monsters/SpawnMapHeaderShortened", "Header 'Spawn.Map' not found in the sheet.")]
    [InlineData("Rpg/Monsters/WeaknessThirdColumnAdded", "Column 'Weakness[2]' exceeds the maximum count (2) declared with [Length] for 'Weakness'.")]
    [InlineData("Rpg/Monsters/WeaknessColumnsDeleted", "Header 'Weakness[0]' not found in the sheet.")]
    [InlineData("School/Students/PhoneColumnCopiedTwice", "Sheet header 'Phone' appears more than once (cells K3, O3)")]
    public void WrongHeader_FailsExtraction(string brokenWorkbook, params string[] expected)
    {
        using var workspace = new ScenarioWorkspace();
        ExtractionAssert.FailsWith(workspace.RunBroken(brokenWorkbook), expected);
    }

    [Fact]
    public void StudentsPhoneColumnDeleted_FailsWithHeaderNotFound_AndWritesNoCsv()
    {
        using var workspace = new ScenarioWorkspace();
        workspace.UseBroken("School/Students/PhoneColumnDeleted");

        var result = workspace.RunSchool();

        ExtractionAssert.FailsWith(
            result,
            "Sheet 'Students' of workbook 'School' (record ScenarioTest.Records.School.StudentRecord): Header 'Phone' not found in the sheet.",
            "Extraction failed for 1 record(s). No CSV files were written.");
        Assert.Contains("Start cell of the header row: B3", result.LogLines);
        Assert.Contains(result.LogLines, x => x.EndsWith("IsDormitory, 비고 }", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Errors, x => x.Contains('"', StringComparison.Ordinal));
        ExtractionAssert.HasNoStackTrace(result);
        Assert.False(File.Exists(Path.Combine(workspace.CsvSchool, "School.Students.csv")));
    }

    [Fact]
    public void HeaderMistakeInSchoolAndCellMistakeInLibrary_ReportsBothInWorkbookOrder()
    {
        using var workspace = new ScenarioWorkspace();
        workspace.UseBroken("School/Students/PhoneColumnDeleted");
        workspace.UseBroken("Library/BookTalks/BookTalkRoomIdNotGuid");

        var result = workspace.RunSchool();

        ExtractionAssert.FailsWith(result, "Extraction failed for 2 record(s). No CSV files were written.");
        Assert.Equal(2, result.ErrorsWithoutSummary.Count);
        Assert.Contains("Sheet 'BookTalks' of workbook 'Library'", result.ErrorsWithoutSummary[0], StringComparison.Ordinal);
        Assert.Contains("'not-a-guid'", result.ErrorsWithoutSummary[0], StringComparison.Ordinal);
        Assert.Contains("Sheet 'Students' of workbook 'School'", result.ErrorsWithoutSummary[1], StringComparison.Ordinal);
        Assert.Contains("Header 'Phone' not found in the sheet.", result.ErrorsWithoutSummary[1], StringComparison.Ordinal);
        ExtractionAssert.HasNoStackTrace(result);
    }
}
