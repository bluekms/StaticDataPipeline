using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class EnumValueDiagnosticsTests(ITestOutputHelper testOutputHelper)
{
    private const string KeyEnumSkill = "[Key] SkillId Id, string Name";

    [Theory]
    [InlineData("Fireball, Smash, Heal", "Fireball", "0")]
    [InlineData("Fireball = 1, Smash, Heal", "Smash", "2")]
    [InlineData("Fireball = 1, Smash = 2, Heal", "Heal", "3")]
    public void Reports_SDP0037_naming_the_first_member_without_a_value(string members, string member, string value)
    {
        var logger = CreateLogger();

        var diagnostics = Run(members, KeyEnumSkill, string.Empty);

        var diagnostic = Assert.Single(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal("SDP0037", diagnostic.Id);
        var expected = "레코드 'Test.SkillRecord'의 파라미터 'Id': [Key] 로 쓰는 'Test.SkillId' enum 의 '"
            + member
            + "' 멤버에 값이 없습니다. enum 키는 시트에 숫자로 적을 수 있어 "
            + "멤버를 추가하거나 순서를 바꾸면 그 숫자가 가리키는 멤버가 달라집니다. "
            + member
            + " = "
            + value
            + " 처럼 멤버마다 값을 적으세요.";
        Assert.Equal(expected, diagnostic.GetMessage(CultureInfo.GetCultureInfo("ko")));
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[Key] SkillKey Id, string Name", "Id")]
    [InlineData("[Key] int Id, [Length(1)] FrozenDictionary<SkillId, SkillLevel> Levels", "Levels.Skill")]
    public void Reports_SDP0037_for_a_wrapped_key_and_a_dictionary_key(string skillParameters, string path)
    {
        var logger = CreateLogger();

        var diagnostics = Run("Fireball, Heal", skillParameters, string.Empty);

        var diagnostic = Assert.Single(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal("SDP0037", diagnostic.Id);
        var message = diagnostic.GetMessage(CultureInfo.GetCultureInfo("ko"));
        Assert.Contains("파라미터 '" + path + "'", message, StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Fireball = 1, Heal = 2", KeyEnumSkill)]
    [InlineData("Fireball = 1, Heal = Fireball", KeyEnumSkill)]
    [InlineData("Fireball, Heal", "[Key] int Id, SkillId Skill")]
    [InlineData("Fireball, Heal", "[Key] int Id, SkillKey Skill")]
    [InlineData("Fireball, Heal", "[Key] DayOfWeek Id, SkillId Skill")]
    public void Does_not_report_an_enum_with_values_or_an_enum_that_is_not_a_key(string members, string skillParameters)
    {
        var logger = CreateLogger();

        var diagnostics = Run(members, skillParameters, string.Empty);

        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("SkillId", "[ForeignKey(\"Skill\", \"Skill\")] int TargetId")]
    [InlineData("SkillKey", "[ForeignKey(\"Skill\", \"Skill\")] int TargetId")]
    [InlineData("SkillId", "int Kind, [SwitchForeignKey(\"Kind\", \"1\", \"Skill\", \"Skill\")] int TargetId")]
    public void Reports_SDP0233_when_an_int_foreign_key_targets_an_enum_column_without_values(
        string targetType,
        string rewardParameters)
    {
        var logger = CreateLogger();

        var diagnostics = Run("Fireball, Heal", "[Key] int Id, " + targetType + " Skill", rewardParameters);

        var diagnostic = Assert.Single(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal("SDP0233", diagnostic.Id);
        var expected = "레코드 'Test.RewardRecord'의 파라미터 'TargetId': 'Test.SkillId' enum 의 'Fireball' 멤버에 값이 없습니다. "
            + "이 외래 키는 'Test.SkillRecord' 레코드의 'Skill' enum 컬럼을 숫자로 가리킬 수 있어 "
            + "멤버를 추가하거나 순서를 바꾸면 그 숫자가 가리키는 멤버가 달라집니다. Fireball = 0 처럼 멤버마다 값을 적으세요.";
        Assert.Equal(expected, diagnostic.GetMessage(CultureInfo.GetCultureInfo("ko")));
        Assert.Empty(logger.Logs);
    }

    // enum 컬럼과 string 컬럼의 외래 키는 키가 아닌 enum 컬럼을 멤버 이름으로만 가리킨다.
    [Theory]
    [InlineData("Fireball, Heal", "[ForeignKey(\"Skill\", \"Skill\")] SkillId TargetId")]
    [InlineData("Fireball, Heal", "[ForeignKey(\"Skill\", \"Skill\")] string TargetId")]
    [InlineData("Fireball, Heal", "int Kind, [SwitchForeignKey(\"Kind\", \"1\", \"Skill\", \"Skill\")] string TargetId")]
    [InlineData("Fireball = 1, Heal = 2", "[ForeignKey(\"Skill\", \"Skill\")] int TargetId")]
    [InlineData("Fireball = 1, Heal = 2", "[ForeignKey(\"Skill\", \"Skill\")] string TargetId")]
    public void Does_not_report_an_enum_or_string_foreign_key_or_a_target_with_values(string members, string rewardParameters)
    {
        var logger = CreateLogger();

        var diagnostics = Run(members, "[Key] int Id, SkillId Skill", rewardParameters);

        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData(KeyEnumSkill, "int")]
    [InlineData(KeyEnumSkill, "string")]
    [InlineData("[Key] SkillKey Id, string Name", "int")]
    [InlineData("[Key] SkillKey Id, string Name", "string")]
    public void Reports_only_SDP0037_when_the_foreign_key_targets_the_key_column(string skillParameters, string foreignKeyType)
    {
        var logger = CreateLogger();

        var diagnostics = Run("Fireball, Heal", skillParameters, "[ForeignKey(\"Skill\", \"Id\")] " + foreignKeyType + " TargetId");

        var diagnostic = Assert.Single(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal("SDP0037", diagnostic.Id);
        Assert.Empty(logger.Logs);
    }

    private static List<Diagnostic> Run(string members, string skillParameters, string rewardParameters)
    {
        // language=C#
        var source = $$"""
            using System;
            using System.Collections.Frozen;
            using System.Collections.Immutable;
            using Microsoft.Extensions.Logging;
            using Sdp.Attributes;
            using Sdp.Manager;
            using Sdp.Table;

            namespace Test;

            public enum SkillId
            {
                {{members}}
            }

            public sealed record SkillKey(SkillId Value);

            public sealed record SkillLevel([Key] SkillId Skill, int Level);

            [StaticDataRecord("GameItems", "Skills")]
            public sealed partial record SkillRecord({{skillParameters}});

            public partial class SkillTable(ImmutableArray<SkillRecord> records)
                : StaticDataTable<SkillRecord>(records);
            """;

        if (rewardParameters.Length > 0)
        {
            // language=C#
            source += $$"""

                [StaticDataRecord("GameItems", "Rewards")]
                public sealed partial record RewardRecord([Key] int Id, {{rewardParameters}});

                public partial class RewardTable(ImmutableArray<RewardRecord> records)
                    : StaticDataTable<RewardRecord>(records);

                public partial class GameManager(ILogger logger)
                    : StaticDataManager<GameManager.TableSet>(logger)
                {
                    public sealed partial record TableSet(SkillTable Skill, RewardTable Reward);
                }
                """;
        }

        return SourceGeneratorTestHelper.Run(source)
            .Results
            .SelectMany(r => r.Diagnostics)
            .ToList();
    }

    private TestOutputLogger<EnumValueDiagnosticsTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        var logger = factory.CreateLogger<EnumValueDiagnosticsTests>() as TestOutputLogger<EnumValueDiagnosticsTests>;
        if (logger is null)
        {
            throw new InvalidOperationException("로거를 만들지 못했습니다.");
        }

        return logger;
    }
}
