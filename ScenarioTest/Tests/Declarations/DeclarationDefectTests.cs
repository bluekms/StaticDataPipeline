using ScenarioTest.Support;

namespace ScenarioTest.Tests.Declarations;

[Collection(CliCollectionDefinition.Name)]
public class DeclarationDefectTests
{
    [Fact]
    public void SameTypeDeclaredInTwoFiles_FailsWithCompileError()
    {
        using var workspace = new ScenarioWorkspace();
        var schoolTypes = Path.Combine(workspace.RecordsSchool, "SchoolTypes.cs");
        File.Copy(schoolTypes, Path.Combine(workspace.RecordsSchool, "SchoolTypesCopy.cs"));

        var result = workspace.RunSchool();

        ExtractionAssert.FailsWith(result, "CS0101", "already contains a definition for 'Weekday'");
        ExtractionAssert.HasStackTrace(result);
        Assert.False(Directory.Exists(workspace.CsvSchool));
    }

    [Fact]
    public void ComparisonNamingColumnThatDoesNotExist_FailsNamingAttributeAndColumn()
    {
        const string declaration = "[GreaterThanOrEqual(nameof(Start))]";
        const string declarationWithOldName = "[GreaterThanOrEqual(\"Begin\")]";
        using var workspace = new ScenarioWorkspace();
        var recordPath = Path.Combine(workspace.RecordsSchool, "CalendarRecord.cs");
        var recordSource = File.ReadAllText(recordPath);
        Assert.Contains(declaration, recordSource, StringComparison.Ordinal);
        var sourceWithOldName = recordSource.Replace(declaration, declarationWithOldName, StringComparison.Ordinal);
        File.WriteAllText(recordPath, sourceWithOldName);

        var result = workspace.RunSchool();

        ExtractionAssert.FailsWith(
            result,
            "[GreaterThanOrEqual] on parameter '",
            "CalendarRecord.End' refers to column 'Begin', which is not found in the same record.");
        Assert.False(Directory.Exists(workspace.CsvSchool));
    }
}
