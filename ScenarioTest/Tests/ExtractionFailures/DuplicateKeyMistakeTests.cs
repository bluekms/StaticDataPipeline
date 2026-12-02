using ScenarioTest.Support;

namespace ScenarioTest.Tests.ExtractionFailures;

[Collection(CliCollectionDefinition.Name)]
public class DuplicateKeyMistakeTests
{
    [Theory]
    [InlineData("School/Students/StudentIdCopied", "Key 'Id' has duplicate value '20260101'")]
    [InlineData("School/Timetable/TimetableSlotDuplicated", "Key 'Slot' has duplicate value")]
    public void DuplicateKey_FailsExtraction(string brokenWorkbook, params string[] expected)
    {
        using var workspace = new ScenarioWorkspace();

        var result = workspace.RunBroken(brokenWorkbook);

        ExtractionAssert.FailsWith(result, expected);
        ExtractionAssert.HasNoStackTrace(result);
    }
}
