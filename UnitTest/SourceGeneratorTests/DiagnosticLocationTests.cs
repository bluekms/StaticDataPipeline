using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class DiagnosticLocationTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("SDP0010", "int Id, [Range(0, 300)] byte Level", "Level")]
    [InlineData("SDP0008", "int Id, ImmutableArray<int>? Tags", "Tags")]
    [InlineData("SDP0022", "[Key] [NullString(\"\")] int? Id, string Name", "Id")]
    [InlineData("SDP0027", "[LessThan(nameof(Max))] int Min, [GreaterThan(nameof(Min))] int Max", "Max")]
    [InlineData("SDP0023", "int Min, [GreaterThan(\"Missing\")] int Max", "Max")]
    [InlineData("SDP0020", "int Id, [NullString(null)] int? Bonus", "Bonus")]
    [InlineData("SDP0009", "int Id, [SingleColumnCollection(\",\")] FrozenDictionary<int, Keyed> Map", "Map")]
    [InlineData("SDP0010", "int Id, [Range(\"AB\", \"E\")] char Grade", "Grade")]
    [InlineData("SDP0011", "int Id, [Range(\"0\", \"10\")] int Level", "Level")]
    [InlineData("SDP0014", "int Id, [Length(0)] ImmutableArray<int> Tags", "Tags")]
    [InlineData("SDP0015", "int Id, [Length(5, 3)] ImmutableArray<int> Tags", "Tags")]
    [InlineData("SDP0015", "int Id, [Range(5, 3)] int Level", "Level")]
    [InlineData("SDP0015", "int Id, [Range(\"E\", \"A\")] char Grade", "Grade")]
    [InlineData("SDP0016", "int Id, [Length(3)] int Level", "Level")]
    [InlineData("SDP0017", "int Id, [Length(1)] FrozenDictionary<int, NoKey> Map", "Map")]
    [InlineData("SDP0018", "int Id, [Length(1)] FrozenDictionary<string, Keyed> Map", "Map")]
    [InlineData("SDP0019", "int Id, [Length(-1, 3)] ImmutableArray<int> Tags", "Tags")]
    [InlineData("SDP0021", "int Id, NullableId Item", "Item")]
    [InlineData("SDP0033", "int Id, Empty Slot", "Slot")]
    [InlineData("SDP0034", "int Id, [Length(3, 3)] ImmutableArray<int> Tags", "Tags")]
    [InlineData("SDP0037", "[Key] Rank Id, string Name", "Id")]
    [InlineData("SDP0037", "int Id, [Length(1)] FrozenDictionary<Rank, Ranked> Map", "Map")]
    public void ParameterDiagnostic_IsLocatedOnTheParameter(string diagnosticId, string parameters, string expected)
    {
        var logger = CreateLogger();

        var location = FindLocationText(diagnosticId, string.Empty, parameters);

        Assert.Equal(expected, location);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NestedParameterDiagnostic_IsLocatedOnTheOuterParameter()
    {
        var logger = CreateLogger();

        var location = FindLocationText("SDP0010", string.Empty, "int Id, Inner Pos");

        Assert.Equal("Pos", location);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void MultipleKeyDiagnostic_IsLocatedOnTheSecondKeyParameter()
    {
        var logger = CreateLogger();

        var location = FindLocationText("SDP0003", string.Empty, "[Key] int Id, [Key] string Name, int Count");

        Assert.Equal("Name", location);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("SDP0028", "[Interval(\"Missing\", nameof(End))]", "int Start, int End", "Interval(\"Missing\", nameof(End))")]
    [InlineData("SDP0029", "[Interval(nameof(Start), nameof(End))]", "int Start, long End", "Interval(nameof(Start), nameof(End))")]
    public void IntervalDiagnostic_IsLocatedOnTheAttribute(
        string diagnosticId,
        string attribute,
        string parameters,
        string expected)
    {
        var logger = CreateLogger();

        var location = FindLocationText(diagnosticId, attribute, parameters);

        Assert.Equal(expected, location);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void RecordDiagnostic_StaysOnTheRecordName()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public sealed record Foo(int Id, string Name);
            """;

        var result = SourceGeneratorTestHelper.Run(source);
        var diagnostic = Assert.Single(result.Diagnostics, d => d.Id == "SDP0001");
        var location = diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);

        Assert.Equal("Foo", location);
        Assert.Empty(logger.Logs);
    }

    private static string FindLocationText(string diagnosticId, string recordAttribute, string parameters)
    {
        // language=C#
        var source = $$"""
            using System;
            using System.Collections.Frozen;
            using System.Collections.Immutable;
            using Sdp.Attributes;
            namespace Test;

            public sealed record Inner([Range(0, 300)] byte Value);

            public sealed record Keyed([Key] int Id, int Count);

            public sealed record NoKey(int Count);

            public sealed record NullableId(int? Value);

            public sealed record Empty();

            public enum Rank
            {
                Low,
                High,
            }

            public sealed record Ranked([Key] Rank Grade, int Count);

            [StaticDataRecord("File", "Sheet")]
            {{recordAttribute}}
            public sealed partial record Foo({{parameters}});
            """;

        var result = SourceGeneratorTestHelper.Run(source);
        var diagnostic = Assert.Single(result.Diagnostics, d => d.Id == diagnosticId);

        return diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);
    }

    private TestOutputLogger<DiagnosticLocationTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<DiagnosticLocationTests>() is not TestOutputLogger<DiagnosticLocationTests> logger)
        {
            throw new InvalidOperationException("로거를 만들지 못했습니다.");
        }

        return logger;
    }
}
