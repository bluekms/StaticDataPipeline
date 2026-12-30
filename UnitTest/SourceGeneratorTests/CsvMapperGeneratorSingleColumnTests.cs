using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class CsvMapperGeneratorSingleColumnTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void Emits_single_column_array_helper_for_ImmutableArray_with_separator()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System.Collections.Immutable;
            using Sdp.Attributes;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                [SingleColumnCollection(",")] ImmutableArray<int> Tags);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains("__MapSingleArray_Tags(headers, values, string.Empty)", code);
        Assert.Contains(".Split(\",\")", code);
        Assert.Contains("parts[i].Trim()", code);
        Assert.Contains("MoveToImmutable", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Emits_single_column_set_helper_with_count_range_check()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System.Collections.Frozen;
            using Sdp.Attributes;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                [SingleColumnCollection("|")][Length(1, 5)] FrozenSet<string> Labels);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains("__MapSingleSet_Labels(headers, values, string.Empty)", code);
        Assert.Contains(".Split(\"|\")", code);
        Assert.Contains("set.Count < 1", code);
        Assert.Contains("set.Count > 5", code);
        Assert.Contains("global::Sdp.Csv.CsvMapperHelper.DuplicateSetValue(__e, __k)", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("ImmutableArray<ItemId>", "__MapSingleArray_ItemIds(headers, values, string.Empty)")]
    [InlineData("FrozenSet<ItemId>", "__MapSingleSet_ItemIds(headers, values, string.Empty)")]
    public void Emits_single_column_helper_for_branding_elements(string collectionType, string expectedCall)
    {
        var logger = CreateLogger();

        // language=C#
        const string template = """
            using System.Collections.Frozen;
            using System.Collections.Immutable;
            using Sdp.Attributes;
            namespace Test;

            public readonly record struct ItemId(int Value);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                [SingleColumnCollection(",")] __COLLECTION__ ItemIds);
            """;
        var source = template.Replace("__COLLECTION__", collectionType, StringComparison.Ordinal);

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains(expectedCall, code);
        Assert.Contains("new global::Test.ItemId(global::Sdp.Csv.CsvMapperHelper.ParseInt32(__raw, __k))", code);
        Assert.DoesNotContain("__MapNested_", code);

        Assert.Empty(result.Diagnostics);
        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[SingleColumnCollection(\",\")] ImmutableArray<Level> Levels, Level Main", "\"Main\"")]
    [InlineData("Level Main, [SingleColumnCollection(\",\")] ImmutableArray<Level> Levels", "\"Main\"")]
    [InlineData("[SingleColumnCollection(\",\")] FrozenSet<Level> Levels, [Length(2)] ImmutableArray<Level> Main", "__k0")]
    public void Emits_nested_mapper_once_when_branding_is_also_read_from_its_own_column(string parameters, string mapperKey)
    {
        var logger = CreateLogger();

        // language=C#
        const string template = """
            using System.Collections.Frozen;
            using System.Collections.Immutable;
            using Sdp.Attributes;
            namespace Test;

            public readonly record struct Level([Range(1, 99)] int Value);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                __PARAMETERS__);
            """;
        var source = template.Replace("__PARAMETERS__", parameters, StringComparison.Ordinal);

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        var mapperDeclarations = code.Split("private static global::Test.Level __MapNested_1_Level(").Length - 1;
        Assert.Equal(1, mapperDeclarations);
        Assert.Contains("__MapNested_1_Level(headers, values, " + mapperKey + ")", code);

        Assert.Empty(result.Diagnostics);
        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("public sealed record Subject(int Code, string Title);", "ImmutableArray<Subject> Subjects")]
    [InlineData("public sealed record Subject(int Code, string Title);", "FrozenSet<Subject> Subjects")]
    [InlineData("public readonly record struct Subject(int Code);", "ImmutableArray<Subject?> Subjects")]
    public void Reports_SDP0004_for_single_column_elements_other_than_branding(string elementDeclaration, string parameter)
    {
        var logger = CreateLogger();

        // language=C#
        const string template = """
            using System.Collections.Frozen;
            using System.Collections.Immutable;
            using Sdp.Attributes;
            namespace Test;

            __ELEMENT__

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                [SingleColumnCollection(",")] __PARAMETER__);
            """;
        var source = template
            .Replace("__ELEMENT__", elementDeclaration, StringComparison.Ordinal)
            .Replace("__PARAMETER__", parameter, StringComparison.Ordinal);

        var result = SourceGeneratorTestHelper.Run(source);

        Assert.Contains(result.Diagnostics, d => d.Id == "SDP0004" && d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    private TestOutputLogger<CsvMapperGeneratorSingleColumnTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<CsvMapperGeneratorSingleColumnTests>()
            is not TestOutputLogger<CsvMapperGeneratorSingleColumnTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
