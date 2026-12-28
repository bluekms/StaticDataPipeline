using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.ForeignKeyTests;

public partial class ForeignKeyWrappedEnumKeyTests(ITestOutputHelper testOutputHelper)
{
    private TestOutputLogger<ForeignKeyWrappedEnumKeyTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ForeignKeyWrappedEnumKeyTests>()
            is not TestOutputLogger<ForeignKeyWrappedEnumKeyTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했습니다.");
        }

        return logger;
    }

    private enum SkillId
    {
        Fireball = 1001,
        Heal = 1002,
    }

    private sealed record SkillKey(SkillId Value);

    [StaticDataRecord("Skill", "Sheet1")]
    private sealed partial record SkillRecord([Key] SkillKey Id, string Name);

    [StaticDataRecord("Kind", "Sheet1")]
    private sealed partial record KindRecord([Key] int Id, [ForeignKey("Skill", "Id")] SkillId Skill);

    [StaticDataRecord("Ref", "Sheet1")]
    private sealed partial record RefRecord(
        [Key] int Id,
        [ForeignKey("Skill", "Id")] SkillId ByEnum,
        [ForeignKey("Skill", "Id")] SkillKey ByWrapper,
        [ForeignKey("Skill", "Id")] int ByNumber,
        [ForeignKey("Skill", "Id")] string ByName,
        [ForeignKey("Kind", "Skill")] SkillId ByKind, // 키를 가리키는 외래 키 컬럼을 다시 가리킨다
        [ForeignKey("Kind", "Skill")] int ByKindNumber,
        [ForeignKey("Kind", "Skill")] string ByKindName); // 키가 아닌 컬럼을 가리켜 멤버 이름만 받는다

    private partial class SkillTable(ImmutableArray<SkillRecord> records)
        : StaticDataTable<SkillRecord>(records);

    private partial class KindTable(ImmutableArray<KindRecord> records)
        : StaticDataTable<KindRecord>(records);

    private partial class RefTable(ImmutableArray<RefRecord> records)
        : StaticDataTable<RefRecord>(records);

    private partial class WrappedEnumKeyStaticData(ILogger logger)
        : StaticDataManager<WrappedEnumKeyStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(SkillTable Skill, KindTable Kind, RefTable Ref);
    }

    private const string SkillCsv =
        """
        Id,Name
        Fireball,Fire
        1002,Recover
        1003,Unnamed
        """;

    private const string KindCsv =
        """
        Id,Skill
        1,Heal
        2,1003
        """;

    private const string RefHeader = "Id,ByEnum,ByWrapper,ByNumber,ByName,ByKind,ByKindNumber,ByKindName\n";

    private static CsvTestDirectory CreateDirectory(string refRows)
    {
        var dir = new CsvTestDirectory();
        dir.Write("Skill.Sheet1.csv", SkillCsv);
        dir.Write("Kind.Sheet1.csv", KindCsv);
        dir.Write("Ref.Sheet1.csv", RefHeader + refRows);

        return dir;
    }

    [Fact]
    public async Task Load_WrappedEnumKey_ReadsNamesAndNumbersLikeAnEnumKey()
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory("1,Heal,Fireball,1001,Heal,Heal,1002,Heal\n2,1003,1003,1003,1003,1003,1003,Heal\n3,1002,1002,1002,1002,1002,1002,Heal");

        var staticData = new WrappedEnumKeyStaticData(logger);
        await staticData.LoadAsync(dir.Path);

        var skillIds = staticData.Current.Skill.Records.Select(x => x.Id.Value);
        Assert.Equal([SkillId.Fireball, SkillId.Heal, (SkillId)1003], skillIds);

        var undeclared = staticData.Current.Ref.Records[1];
        Assert.Equal((SkillId)1003, undeclared.ByEnum);
        Assert.Equal((SkillId)1003, undeclared.ByWrapper.Value);
        Assert.Equal(1003, undeclared.ByNumber);
        Assert.Equal("1003", undeclared.ByName);
        Assert.Equal((SkillId)1003, undeclared.ByKind);
        Assert.Equal(1003, undeclared.ByKindNumber);
        Assert.Empty(logger.Logs);
    }

    // 숫자는 받지만 가리키는 컬럼에 그 값이 없으면 외래 키 검사가 거부한다. Kind 시트에는 Fireball 행이 없다.
    [Theory]
    [InlineData("1,1004,Heal,1002,Heal,Heal,1002,Heal", "ByEnum", "1004")]
    [InlineData("1,Heal,1004,1002,Heal,Heal,1002,Heal", "ByWrapper", "1004")]
    [InlineData("1,Heal,Heal,1004,Heal,Heal,1002,Heal", "ByNumber", "1004")]
    [InlineData("1,Heal,Heal,1002,1004,Heal,1002,Heal", "ByName", "1004")]
    [InlineData("1,Heal,Heal,1002,heal,Heal,1002,Heal", "ByName", "heal")]
    [InlineData("1,Heal,Heal,1002,Heal,1004,1002,Heal", "ByKind", "1004")]
    [InlineData("1,Heal,Heal,1002,Heal,Fireball,1002,Heal", "ByKind", "Fireball")]
    [InlineData("1,Heal,Heal,1002,Heal,Heal,1001,Heal", "ByKindNumber", "1001")]
    [InlineData("1,Heal,Heal,1002,Heal,Heal,1002,1002", "ByKindName", "1002")]
    [InlineData("1,Heal,Heal,1002,Heal,Heal,1002,1003", "ByKindName", "1003")]
    public async Task Load_ValueMissingFromTheTargetColumn_ThrowsAggregateException(
        string refRow,
        string expectedColumn,
        string expectedValue)
    {
        var logger = CreateLogger();

        using var dir = CreateDirectory(refRow);

        var staticData = new WrappedEnumKeyStaticData(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Contains(expectedColumn, inner.Message, StringComparison.Ordinal);
        Assert.Contains("'" + expectedValue + "'", inner.Message, StringComparison.Ordinal);
        Assert.Single(logger.Logs);
    }
}
