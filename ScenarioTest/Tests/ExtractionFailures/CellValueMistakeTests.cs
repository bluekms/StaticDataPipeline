using ScenarioTest.Support;

namespace ScenarioTest.Tests.ExtractionFailures;

[Collection(CliCollectionDefinition.Name)]
public class CellValueMistakeTests
{
    // 주제별 Broken 폴더의 Excel 파일(노란 셀이 틀린 자리, 메모가 설명)과 추출 로그에 들어 있어야 하는 조각.
    [Theory]
    [InlineData("School/Students/StudentGenderLowercase", "Value 'female' in cell D8 ('Gender') must be a member of enum", "Gender")]
    [InlineData("School/Students/StudentGenderNumber", "Value '1' in cell D8 ('Gender') must be a member of enum", "Gender")]
    [InlineData("School/ClassRooms/ClassRoomGradeOutOfRange", "Value '4' in cell C7 ('Grade') must be between '1' and '3'")]
    [InlineData("School/ClassRooms/ClassRoomFloorOutOfRange", "Value '-2' in cell D7 ('Floor') must be between '-1' and '5'")]
    [InlineData("School/Students/StudentPhoneMissingDigit", "Value '010-1234-567' in cell K7 ('Phone')", "must match pattern")]
    [InlineData("School/Grades/GradesAttendanceFourMonths", "contains 4 element(s)", "takes exactly 5")]
    [InlineData("School/Grades/GradeRankBeyondE", "Value 'F' in cell E4 ('Scores[0].Rank') must be between 'A' and 'E'")]
    [InlineData("School/Clubs/ClubMeetingDayNotDayOfWeek", "'Funday'")]
    [InlineData("School/Calendar/CalendarStartSlashText", "Value '2026/03/02' in cell D4 ('Start') cannot be read as DateOnly. Format: yyyy-MM-dd (e.g. 2026-01-02)")]
    [InlineData("School/Calendar/CalendarEndBeforeStart", "' in cell E7 ('End') must be greater than or equal to value '", "' in cell D7 ('Start')")]
    [InlineData("Science/Elements/ElementOxidationAboveMax", "' in cell J5 ('CommonOxidation') must be less than or equal to value '", "' in cell L5 ('MaxOxidation')")]
    [InlineData("Science/Elements/ElementOxidationBelowMin", "' in cell J4 ('CommonOxidation') must be greater than or equal to value '", "' in cell K4 ('MinOxidation')")]
    [InlineData("Science/Elements/ElementBoilingBelowMelting", "Value '1134' in cell H6 ('BoilingPointK') must be greater than value '1811' in cell G6 ('MeltingPointK')")]
    [InlineData("Science/Elements/ElementIsotopeRangeReversed", "Value '21' in cell P7 ('Isotopes.Heaviest') must be greater than or equal to value '168' in cell O7 ('Isotopes.Lightest')")]
    [InlineData("School/Timetable/TimetableStartTimeNoLeadingZero", "'8:40'")]
    [InlineData("School/Timetable/TimetableStartTimeAfterSchool", "Value '18:00' in cell E4 ('StartTime') must be between '08:00' and '17:00'")]
    [InlineData("Rpg/EventPeriods/EventPeriodOverlapsInSameEvent", "Intervals overlap: value '2026-12-03' in cell E4 ('EndDay'), value '2026-12-03' in cell D5 ('StartDay')")]
    [InlineData("Rpg/EventPeriods/EventPeriodEndWithTime", "EventPeriodServerRecord", "EventPeriodClientRecord", "'2026-12-03 18:00:00'")]
    [InlineData("Rpg/Items/ItemPriceThousandsText", "Value '1,000' in cell G4 ('Price') cannot be read as uint.")]
    [InlineData("Rpg/Items/ItemPriceDecimalText", "'150.0'")]
    [InlineData("Rpg/Items/ItemIdOutsideBand", "Value '99999' in cell B6 ('Id') must be between '10000' and '19999'")]
    [InlineData("Rpg/Monsters/MonsterSkillUndeclared", "'Lightning'")]
    [InlineData("Rpg/Quests/QuestBonusRarityReversed", "Value 'Common=0' in cell P5 ('MaxBonusRarity') must be greater than or equal to value 'Uncommon=1' in cell O5 ('MinBonusRarity')")]
    [InlineData("Rpg/Skills/SkillIdUndeclaredName", "Value 'Lightning' in cell B6 ('Id') must be a member of enum", "or an integer of its underlying type")]
    [InlineData("Rpg/Shop/ShopSaleStartWithoutOffset", "'2026-03-01 00:00:00'")]
    [InlineData("Rpg/Shop/ShopSaleDurationWithoutUnit", "'7'")]
    [InlineData("School/Cafeteria/CafeteriaMenuDoubleComma", "Value '' in cell D4 ('Menu') must match pattern '.+'.")]
    [InlineData("School/Cafeteria/CafeteriaAllergensDoubleDot", "Value '' in cell E4 ('Allergens') cannot be read as byte.")]
    [InlineData("School/Cafeteria/CafeteriaMenuBlank", "contains 0 element(s)", "between 1 and 8")]
    [InlineData("School/Timetable/TimetableStartTimeWithSeconds", "1899-12-31 08:40:30")]
    [InlineData("School/Students/StudentBirthDateWithTime", "2010-04-17 10:30:00")]
    [InlineData("Library/BookTalks/BookTalkRoomIdNotGuid", "'not-a-guid'")]
    public void WrongCellValue_FailsExtractionNamingTheValue(string brokenWorkbook, params string[] expected)
    {
        using var workspace = new ScenarioWorkspace();

        var result = workspace.RunBroken(brokenWorkbook);

        ExtractionAssert.FailsWith(result, expected);
        ExtractionAssert.HasNoStackTrace(result);
    }

    [Fact]
    public void TeacherMainSubjectWithSurroundingSpaces_WarnsOnceAndFailsEnum()
    {
        using var workspace = new ScenarioWorkspace();
        workspace.UseBroken("School/Teachers/TeacherSubjectWithSpaces");

        var result = workspace.RunSchool();

        ExtractionAssert.FailsWith(result, "Value ' Math ' in cell E4 ('MainSubject') must be a member of enum");
        var warning = Assert.Single(result.Warnings);
        Assert.Contains("' Math '", warning, StringComparison.Ordinal);
    }
}
