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
        ExtractionAssert.HasNoStackTrace(result);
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
            "End' of record 'ScenarioTest.Records.School.CalendarRecord' refers to column 'Begin', which is not found in the same record.",
            "1 error(s) found in record declarations.");
        ExtractionAssert.HasNoStackTrace(result);
        Assert.False(Directory.Exists(workspace.CsvSchool));
    }

    [Fact]
    public void NullableKeyWithoutNullString_ReportsEachViolationOnItsOwnLine_WithoutStackTrace()
    {
        // language=C#
        const string brokenRecord =
            """
            using Sdp.Attributes;

            namespace ScenarioTest.Records.School;

            [StaticDataRecord("School", "Students")]
            public sealed partial record BrokenRecord([Key] int? Id);
            """;
        using var workspace = new ScenarioWorkspace();
        File.WriteAllText(Path.Combine(workspace.RecordsSchool, "BrokenRecord.cs"), brokenRecord);

        var result = workspace.RunSchool();

        const string where = "Parameter 'Id' of record 'ScenarioTest.Records.School.BrokenRecord': ";
        ExtractionAssert.FailsWith(
            result,
            where + "a parameter with [Key] cannot be nullable.",
            where + "a nullable type must have [NullString].",
            "2 error(s) found in record declarations.");
        Assert.Equal(3, result.Errors.Count);
        ExtractionAssert.HasNoStackTrace(result);
        Assert.False(Directory.Exists(workspace.CsvSchool));
    }

    [Fact]
    public void RecordWithoutParametersAsParameterType_FailsNamingBothRecords()
    {
        // language=C#
        const string brokenRecord =
            """
            using Sdp.Attributes;

            namespace ScenarioTest.Records.School;

            public sealed record Locker();

            [StaticDataRecord("School", "Students")]
            public sealed partial record BrokenRecord([Key] int Id, Locker Locker);
            """;
        using var workspace = new ScenarioWorkspace();
        File.WriteAllText(Path.Combine(workspace.RecordsSchool, "BrokenRecord.cs"), brokenRecord);

        var result = workspace.RunSchool();

        ExtractionAssert.FailsWith(
            result,
            "Parameter 'Locker' of record 'ScenarioTest.Records.School.BrokenRecord': ",
            "record 'ScenarioTest.Records.School.Locker' has no parameters without [Ignore].",
            "1 error(s) found in record declarations.");
        Assert.Equal(2, result.Errors.Count);
        ExtractionAssert.HasNoStackTrace(result);
        Assert.False(Directory.Exists(workspace.CsvSchool));
    }
}
