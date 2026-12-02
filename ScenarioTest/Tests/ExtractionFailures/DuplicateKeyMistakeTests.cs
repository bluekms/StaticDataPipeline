using ScenarioTest.Support;

namespace ScenarioTest.Tests.ExtractionFailures;

[Collection(CliCollectionDefinition.Name)]
public class DuplicateKeyMistakeTests
{
    [Theory]
    [InlineData("School/Students/StudentIdCopied", "Duplicate key in column 'Id': '20260101' (cells B7, B10).")]
    [InlineData("School/Timetable/TimetableSlotDuplicated", "Duplicate key in column 'Slot.ClassRoomId', 'Slot.Day', 'Slot.Period': '102', 'Mon', '1' (cells B6, B7).")]
    public void DuplicateKey_FailsExtraction(string brokenWorkbook, params string[] expected)
    {
        using var workspace = new ScenarioWorkspace();

        var result = workspace.RunBroken(brokenWorkbook);

        ExtractionAssert.FailsWith(result, expected);
        ExtractionAssert.HasNoStackTrace(result);
    }
}
