using ScenarioTest.Support;

namespace ScenarioTest.Tests.LoadFailures;

[Collection(CliCollectionDefinition.Name)]
public class CsvTamperingTests(ExtractedCsvFixture fixture)
{
    [Fact]
    public async Task QuestKillTargetHandEditedToUnknownMonster_FailsNamingFileRowAndColumn()
    {
        using var csv = fixture.CopyRpgCsv();
        csv.Edit("Rpg.Quests.csv", x => x.Set("Id", "2", "Kill.Monster", "Orc"));

        await LoadAssert.FailsWithSingle(
            Load.Rpg(csv.Root),
            LoadAssert.TablesFailed,
            "[Rpg.Quests.csv] CSV row 3 (record 'QuestRecord')",
            "Value 'Orc' in column 'Kill.Monster' is not a defined member of",
            "MonsterId");
    }

    [Fact]
    public async Task QuestBonusRarityHandEditedBelowMin_FailsShowingEnumOrder()
    {
        using var csv = fixture.CopyRpgCsv();
        csv.Edit("Rpg.Quests.csv", x => x.Set("Id", "3", "MaxBonusRarity", "Uncommon"));

        await LoadAssert.FailsWithSingle(
            Load.Rpg(csv.Root),
            LoadAssert.TablesFailed,
            "[Rpg.Quests.csv] CSV row 4 (record 'QuestRecord')",
            "Value 'Uncommon=1' in column 'MaxBonusRarity' must be greater than or equal to value 'Rare=2' in column 'MinBonusRarity'.");
    }

    [Fact]
    public async Task EventPeriodHandEditedToOverlap_FailsInBothServerAndClientTables()
    {
        using var csv = fixture.CopyRpgCsv();
        csv.Edit("Rpg.EventPeriods.csv", x => x.Set("Id", "2", "StartDay", "2026-12-03"));

        var exception = await LoadAssert.FailsWithAggregate(Load.Rpg(csv.Root), LoadAssert.TablesFailed);

        Assert.Equal(2, exception.InnerExceptions.Count);
        LoadAssert.ContainsAll(
            exception,
            "[Rpg.EventPeriods.csv] Intervals overlap: 'EventPeriodServerRecord[Id=1]' ('EndDay=2026-12-03') and 'EventPeriodServerRecord[Id=2]' ('StartDay=2026-12-03')",
            "[Rpg.EventPeriods.csv] Intervals overlap: 'EventPeriodClientRecord[Id=1]' ('EndDay=2026-12-03') and 'EventPeriodClientRecord[Id=2]' ('StartDay=2026-12-03')");
    }

    [Fact]
    public async Task CalendarEndHandEditedBeforeStart_FailsNamingFileRowAndBothColumns()
    {
        using var csv = fixture.CopySchoolCsv();
        csv.Edit("School.Calendar.csv", x => x.Set("Id", "4", "End", "2026-09-23"));

        await LoadAssert.FailsWithSingle(
            Load.School(csv.Root),
            LoadAssert.TablesFailed,
            "[School.Calendar.csv] CSV row 5 (record 'CalendarRecord')",
            "Value '2026-09-23' in column 'End' must be greater than or equal to value '2026-09-24' in column 'Start'.");
    }

    [Fact]
    public async Task StudentsCsvEmptied_FailsGradeForeignKeysAgainstEmptyTable()
    {
        using var csv = fixture.CopySchoolCsv();
        csv.Edit("School.Students.csv", x => x.Rows.Clear());

        var exception = await LoadAssert.FailsWithAggregate(Load.School(csv.Root), LoadAssert.FkFailed);

        LoadAssert.ContainsAll(exception, "GradeRecord", "StudentTable.Id");
    }

    [Fact]
    public async Task GradeRowCopiedForSameStudent_FailsKeyDuplicate()
    {
        using var csv = fixture.CopySchoolCsv();
        csv.Edit("School.Grades.csv", x => x.DuplicateRow("StudentId.Value", "20260101"));

        await LoadAssert.FailsWithSingle(
            Load.School(csv.Root),
            LoadAssert.TablesFailed,
            "[School.Grades.csv] Duplicate key '20260101' in record 'GradeRecord'.");
    }

    [Fact]
    public async Task BuffRowCopied_FailsKeyDuplicateOnce_ThoughBuffAndDebuffTablesReadTheSameCsv()
    {
        using var csv = fixture.CopyRpgCsv();
        csv.Edit("Rpg.Buffs.csv", x => x.DuplicateRow("Id", "3"));

        await LoadAssert.FailsWithSingle(
            Load.Rpg(csv.Root),
            LoadAssert.TablesFailed,
            "[Rpg.Buffs.csv] Duplicate key '3' in record 'BuffRecord'.");
    }

    [Theory]
    [InlineData("26", "BoilingPointK", "1811", "CSV row 6", "Value '1811' in column 'BoilingPointK' must be greater than value '1811' in column 'MeltingPointK'.")]
    [InlineData("79", "Isotopes.Heaviest", "21", "CSV row 7", "Value '21' in column 'Isotopes.Heaviest' must be greater than or equal to value '168' in column 'Isotopes.Lightest'.")]
    public async Task ElementRangeHandEditedOutOfOrder_FailsNamingBothColumns(
        string number,
        string column,
        string value,
        string expectedRow,
        string expectedMessage)
    {
        using var csv = fixture.CopyScienceCsv();
        csv.Edit("Science.Elements.csv", x => x.Set("Number", number, column, value));

        await LoadAssert.FailsWithSingle(
            Load.Science(csv.Root),
            LoadAssert.TablesFailed,
            "[Science.Elements.csv] " + expectedRow + " (record 'ElementRecord')",
            expectedMessage);
    }

    [Fact]
    public async Task ElementNumberTypedTwice_FailsKeyDuplicate_ThoughElementTableHasNoKeyIndex()
    {
        using var csv = fixture.CopyScienceCsv();
        csv.Edit("Science.Elements.csv", x => x.Set("Number", "79", "Number", "26"));

        await LoadAssert.FailsWithSingle(
            Load.Science(csv.Root),
            LoadAssert.TablesFailed,
            "[Science.Elements.csv] Duplicate key '26' in record 'ElementRecord'.");
    }

    [Theory]
    [InlineData("8", "3", "CSV row 5", "Value '3' in column 'CommonOxidation' must be less than or equal to value '2' in column 'MaxOxidation'.")]
    [InlineData("6", "-5", "CSV row 4", "Value '-5' in column 'CommonOxidation' must be greater than or equal to value '-4' in column 'MinOxidation'.")]
    public async Task ElementCommonOxidationHandEditedOutsideMinAndMax_FailsNamingTheBrokenSide(
        string number,
        string commonOxidation,
        string expectedRow,
        string expectedMessage)
    {
        using var csv = fixture.CopyScienceCsv();
        csv.Edit("Science.Elements.csv", x => x.Set("Number", number, "CommonOxidation", commonOxidation));

        await LoadAssert.FailsWithSingle(
            Load.Science(csv.Root),
            LoadAssert.TablesFailed,
            "[Science.Elements.csv] " + expectedRow + " (record 'ElementRecord')",
            expectedMessage);
    }

    [Fact]
    public async Task TwoElementsWithSameSymbol_FailSymbolIndexOnLoad()
    {
        using var csv = fixture.CopyScienceCsv();
        csv.Edit("Science.Elements.csv", x => x.Set("Number", "79", "Symbol", "Fe"));

        await LoadAssert.FailsWithSingle(
            Load.Science(csv.Root),
            LoadAssert.TablesFailed,
            "Duplicate key 'Fe'",
            "ElementRecord");
    }
}
