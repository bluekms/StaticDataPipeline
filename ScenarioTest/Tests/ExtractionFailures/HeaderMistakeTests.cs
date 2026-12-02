using ScenarioTest.Support;

namespace ScenarioTest.Tests.ExtractionFailures;

[Collection(CliCollectionDefinition.Name)]
public class HeaderMistakeTests
{
    [Theory]
    [InlineData("School/Students/PhoneHeaderLowercase", "Record header: 'Phone', sheet header: 'phone'")]
    [InlineData("Rpg/Items/TagsFirstColumnDeleted", "Indexed headers for 'Tags' must run contiguously from [0]")]
    [InlineData("School/Grades/GradesBothStudentIdForms", "Both 'StudentId' and 'StudentId.Value' exist")]
    [InlineData("Rpg/Monsters/SpawnMapHeaderShortened", "Header 'Spawn.Map' not found in the sheet.")]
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

        ExtractionAssert.FailsWith(result, "Header 'Phone' not found in the sheet.");
        Assert.Contains(result.LogLines, x => x.EndsWith("IsDormitory, 비고 }", StringComparison.Ordinal));
        ExtractionAssert.HasNoStackTrace(result);
        Assert.False(File.Exists(Path.Combine(workspace.CsvSchool, "School.Students.csv")));
    }
}
