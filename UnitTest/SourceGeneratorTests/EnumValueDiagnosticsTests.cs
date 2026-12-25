using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

// 숫자가 시트에 적힐 수 있는 enum(키, int 나 string 외래 키의 타겟)은 멤버마다 값을 적어야 한다.
public class EnumValueDiagnosticsTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("Fireball, Smash, Heal", "Fireball", "0")]
    [InlineData("Fireball = 1, Smash, Heal", "Smash", "2")]
    [InlineData("Fireball = 1, Smash = 2, Heal", "Heal", "3")]
    public void Reports_SDP0037_naming_the_first_member_without_a_value(string members, string member, string value)
    {
        var logger = CreateLogger();

        var diagnostic = Assert.Single(Run(members, "[Key] SkillId Id, string Name", "Id", string.Empty), d => d.Id == "SDP0037");

        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        var expected = "레코드 'Test.SkillRecord'의 파라미터 'Id': [Key] 로 쓰는 'Test.SkillId' enum 의 '" + member + "' 멤버에 값이 없습니다. "
            + "enum 키는 시트에 숫자로 적을 수 있어 멤버를 더하거나 순서를 바꾸면 그 숫자가 가리키는 멤버가 달라집니다. "
            + member + " = " + value + " 처럼 멤버마다 값을 적으세요.";
        Assert.Equal(expected, diagnostic.GetMessage(CultureInfo.GetCultureInfo("ko")));
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[Key] SkillKey Id, string Name", "Id")]
    [InlineData("[Key] int Id, [Length(1)] FrozenDictionary<SkillId, SkillLevel> Levels", "Levels.Skill")]
    public void Reports_SDP0037_for_a_wrapped_key_and_a_dictionary_key(string parameters, string path)
    {
        var logger = CreateLogger();

        var diagnostic = Assert.Single(Run("Fireball, Heal", parameters, "Id", string.Empty), d => d.Id == "SDP0037");

        Assert.Contains("파라미터 '" + path + "'", diagnostic.GetMessage(CultureInfo.GetCultureInfo("ko")), StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Fireball = 1, Heal = 2", "[Key] SkillId Id, string Name")]
    [InlineData("Fireball = 1, Heal = Fireball", "[Key] SkillId Id, string Name")]
    [InlineData("Fireball, Heal", "[Key] int Id, SkillId Skill")]
    [InlineData("Fireball, Heal", "[Key] DayOfWeek Id, SkillId Skill")]
    public void Does_not_report_when_every_member_has_a_value_or_the_enum_is_not_a_key(string members, string parameters)
    {
        var logger = CreateLogger();

        var diagnostics = Run(members, parameters, "Id", string.Empty);

        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("SkillId", "int")]
    [InlineData("SkillId", "string")]
    [InlineData("SkillKey", "int")]
    [InlineData("SkillKey", "string")]
    public void Reports_SDP0233_when_an_int_or_string_foreign_key_targets_an_enum_without_values(string targetType, string foreignKeyType)
    {
        var logger = CreateLogger();

        var diagnostics = Run("Fireball, Heal", "[Key] int Id, " + targetType + " Skill", "Skill", foreignKeyType);

        var diagnostic = Assert.Single(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal("SDP0233", diagnostic.Id);
        var expected = "레코드 'Test.RewardRecord'의 파라미터 'TargetId': 'Test.SkillId' enum 의 'Fireball' 멤버에 값이 없습니다. "
            + "이 외래 키는 'Test.SkillRecord' 레코드의 'Skill' enum 컬럼을 숫자로 가리킬 수 있어 멤버를 더하거나 순서를 바꾸면 그 숫자가 가리키는 멤버가 달라집니다. "
            + "Fireball = 0 처럼 멤버마다 값을 적으세요.";
        Assert.Equal(expected, diagnostic.GetMessage(CultureInfo.GetCultureInfo("ko")));
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Fireball, Heal", "SkillId")]
    [InlineData("Fireball = 1, Heal = 2", "int")]
    [InlineData("Fireball = 1, Heal = 2", "string")]
    public void Does_not_report_SDP0233_for_an_enum_foreign_key_or_an_enum_with_values(string members, string foreignKeyType)
    {
        var logger = CreateLogger();

        var diagnostics = Run(members, "[Key] int Id, SkillId Skill", "Skill", foreignKeyType);

        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[Key] SkillId Id, string Name")]
    [InlineData("[Key] SkillKey Id, string Name")]
    public void Reports_only_SDP0037_when_the_foreign_key_targets_the_key_column(string skillParameters)
    {
        var logger = CreateLogger();

        var diagnostics = Run("Fireball, Heal", skillParameters, "Id", "int");

        var diagnostic = Assert.Single(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal("SDP0037", diagnostic.Id);
        Assert.Empty(logger.Logs);
    }

    private static List<Diagnostic> Run(string members, string skillParameters, string targetColumn, string foreignKeyType)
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

        if (foreignKeyType.Length > 0)
        {
            // language=C#
            source += $$"""

                [StaticDataRecord("GameItems", "Rewards")]
                public sealed partial record RewardRecord(
                    [Key] int Id,
                    [ForeignKey("Skill", "{{targetColumn}}")] {{foreignKeyType}} TargetId);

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
        if (factory.CreateLogger<EnumValueDiagnosticsTests>() is not TestOutputLogger<EnumValueDiagnosticsTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했습니다.");
        }

        return logger;
    }
}
