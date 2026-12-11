using Microsoft.Extensions.Logging.Abstractions;
using ScenarioTest.Managers;
using ScenarioTest.Support;

namespace ScenarioTest.Tests.LoadFailures;

[Collection(CliCollectionDefinition.Name)]
public class ForeignKeyMistakeTests(ExtractedCsvFixture fixture)
{
    [Theory]
    [InlineData("School.Students.csv", "Id", "20260101", "ClassRoomId", "399", "Sheet 'Students' of workbook 'School': Value '399' of 'StudentRecord[Id=20260101].ClassRoomId'", "'ClassRoomTable.Id'")]
    [InlineData("Rpg.Gacha.csv", "Grade", "SSR", "PickupItemIds[1]", "19999", "GachaRecord", "PickupItemIds", "19999", "ItemTable.Id")]
    [InlineData("Rpg.Monsters.csv", "Id", "Slime", "Drops[1].ItemId", "19999", "Value '19999' of 'MonsterRecord[Id=Slime].Drops[1].ItemId'", "'ItemTable.Id'")]
    [InlineData("Rpg.Shop.csv", "Id", "1", "Prices[1].Key.Currency", "999", "Value '999' of 'ShopRecord[Id=1].Prices[Key.Currency=999, Key.Kind=Sale].Key.Currency'", "'CurrencyTable.Id'")]
    [InlineData("Rpg.Rewards.csv", "Id", "3", "TargetId", "10001", "Value '10001' of 'RewardRecord[Id=3]", ".TargetId'", "(when column 'Kind' is 'Currency')")]
    [InlineData("Rpg.Rewards.csv", "Id", "1", "TargetId", "77777", "Value '77777' of 'RewardRecord[Id=1].TargetId'", "'ItemTable.Id'", "(when column 'Kind' is 'Item')")]
    [InlineData("Rpg.Rewards.csv", "Id", "4", "TargetId", "1009", "Value '1009' of 'RewardRecord[Id=4].TargetId'", "'SkillTable.Id'", "(when column 'Kind' is 'Skill')")]
    [InlineData("Rpg.SeasonPass.csv", "Id", "2", "RewardId", "99", "Value '99' of 'SeasonPassRecord[Id=2].RewardId'", "'PremiumRewardTable.Id'", "(when column 'IsPremium' is 'true')")]
    [InlineData("Rpg.SeasonRewards.csv", "Id", "1", "SeasonStartDay", "2026-07-01", "no [SwitchForeignKey] condition matches value '2026-07-01' in column 'SeasonStartDay'")]
    [InlineData("Rpg.SeasonRewards.csv", "Id", "1", "ItemId", "29999", "SeasonRewardRecord", "ItemId", "29999", "SeasonItemTable.Id", "(when column 'SeasonStartDay' is '2026-06-01')")]
    [InlineData("Rpg.SeasonRewards.csv", "Id", "2", "ItemId", "39999", "SeasonRewardRecord", "ItemId", "39999", "SeasonItemTableV2.Id", "(when column 'SeasonStartDay' is '2026-11-01')")]
    [InlineData("Rpg.PremiumRewards.csv", "Id", "1", "ItemId", "19999", "PremiumRewardRecord", "ItemId", "19999", "ItemTable.Id")]
    [InlineData("Rpg.Quests.csv", "Id", "3", "PrevQuestId", "99", "Value '99' of 'QuestRecord[Id=3].PrevQuestId'", "'QuestTable.Id'")]
    [InlineData("Rpg.Quests.csv", "Id", "2", "Collect.Item", "19999", "Value '19999' of 'QuestRecord[Id=2].Collect.Item'", "'ItemTable.Id'")]
    [InlineData("Rpg.Quests.csv", "Id", "1", "Rewards[1].Item", "19999", "Value '19999' of 'QuestRecord[Id=1].Rewards", ".Item'", "'ItemTable.Id'")]
    public async Task OneCellPointsAtMissingTarget_FailsNamingRowColumnAndTarget(
        string csvFile,
        string keyHeader,
        string key,
        string header,
        string value,
        params string[] expected)
    {
        using var csv = fixture.CopyCsvFor(csvFile);
        csv.Edit(csvFile, x => x.Set(keyHeader, key, header, value));

        await LoadAssert.FailsWithSingle(Load.ForCsv(csv.Root, csvFile), LoadAssert.FkFailed, expected);
    }

    [Fact]
    public async Task BookTalkPresenterNotEnrolled_FailsAcrossWorkbooks()
    {
        using var csv = fixture.CopySchoolCsv();
        csv.Edit("Library.BookTalks.csv", x => x.Rows[2][x.ColumnIndex("Presenter")] = "20250999");

        await LoadAssert.FailsWithSingle(
            Load.School(csv.Root),
            LoadAssert.FkFailed,
            "BookTalkRecord",
            "Presenter",
            "20250999",
            "StudentTable.Id");
    }

    [Fact]
    public async Task MonsterSkillNotInSkills_FailsWithPositionInsideTheCell()
    {
        using var csv = fixture.CopyRpgCsv();
        csv.Edit("Rpg.Skills.csv", x => x.Rows.Remove(x.Row("Id", "Heal")));

        await LoadAssert.FailsWithSingle(
            Load.Rpg(csv.Root),
            LoadAssert.FkFailed,
            "Value 'Heal' of 'MonsterRecord[Id=BossDragon].Skills[2]'",
            "'SkillTable.Id'");
    }

    [Fact]
    public async Task GoblinNotInMonsters_FailsForQuestKillTargetAndStageBoss()
    {
        using var csv = fixture.CopyRpgCsv();
        csv.Edit("Rpg.Monsters.csv", x => x.Rows.Remove(x.Row("Id", "1002")));

        var exception = await LoadAssert.FailsWithAggregate(Load.Rpg(csv.Root), LoadAssert.FkFailed);

        Assert.Equal(3, exception.InnerExceptions.Count);
        LoadAssert.ContainsAll(
            exception,
            "Value 'Goblin' of 'QuestRecord[Id=2].Kill.Monster' not found in 'MonsterTable.Id'",
            "Value 'Goblin' of 'StageServerRecord[Id=2].Boss' not found in 'MonsterTable.Id'",
            "Value 'Goblin' of 'StageClientRecord[Id=2].Boss' not found in 'MonsterTable.Id'");
    }

    [Theory]
    [InlineData("de-DE", "not found in 'ClassRoomTable.Id'")]
    [InlineData("ko-KR", "'School' Excel 파일의 'Students' 시트: 'StudentRecord[Id=20260101].ClassRoomId'의 '399' 값이 'ClassRoomTable.Id'에 없습니다.")]
    public async Task FkMessageLanguage_FollowsUICultureWithEnglishFallback(string cultureName, string expected)
    {
        using var culture = CultureScope.Of(cultureName);
        using var csv = fixture.CopySchoolCsv();
        csv.Edit("School.Students.csv", x => x.Set("Id", "20260101", "ClassRoomId", "399"));
        var school = new SchoolStaticData(NullLogger.Instance);

        var exception = await Record.ExceptionAsync(() => school.LoadAsync(csv.Root));

        var aggregate = Assert.IsType<AggregateException>(exception);
        LoadAssert.ContainsAll(Assert.Single(aggregate.InnerExceptions), expected);
    }
}
