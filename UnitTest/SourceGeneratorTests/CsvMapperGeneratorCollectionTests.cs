using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class CsvMapperGeneratorCollectionTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void Emits_array_helper_for_ImmutableArray_of_string()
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
                [Length(3)] ImmutableArray<string> Departments);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains("__MapArray_Departments(headers, values, string.Empty)", code);
        Assert.Contains("ImmutableArray.CreateBuilder<string>(3)", code);
        Assert.Contains("\"Departments[0]\"", code);
        Assert.Contains("\"Departments[1]\"", code);
        Assert.Contains("\"Departments[2]\"", code);
        Assert.Contains("MoveToImmutable", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Emits_array_helper_for_ImmutableArray_of_int()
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
                [Length(2)] ImmutableArray<int> Grades);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains("ImmutableArray.CreateBuilder<int>(2)", code);
        Assert.Contains("\"Grades[0]\"", code);
        Assert.Contains("global::Sdp.Csv.CsvMapperHelper.ParseInt32(values[headers[__k0]], __k0)", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Emits_set_helper_for_FrozenSet_of_int()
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
                [Length(2)] FrozenSet<int> Grades);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains("__MapSet_Grades(headers, values, string.Empty)", code);
        Assert.Contains("HashSet<int>(2)", code);
        Assert.Contains("global::Sdp.Csv.CsvMapperHelper.DuplicateSetValue(__e0, __base)", code);
        Assert.Contains("ToFrozenSet(set)", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Duplicate_errors_show_inner_values_and_declared_formats_instead_of_ToString()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System;
            using System.Collections.Frozen;
            using Sdp.Attributes;
            namespace Test;

            public record struct ItemId(int Value);

            public sealed partial record Item(
                [Key] ItemId Id,
                string Name);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                [Length(2)] FrozenDictionary<ItemId, Item> Items,
                [Length(2)][DateTimeFormat("yyyy-MM-dd")] FrozenSet<DateTime> Days);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var code = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs").ToString();
        Assert.Contains("DuplicateDictionaryKey(new string[] { global::System.FormattableString.Invariant($\"{__v0.Id.Value}\") }, __base)", code);
        Assert.Contains("DuplicateSetValue(new string[] { string.Format(global::System.Globalization.CultureInfo.InvariantCulture, \"{0:yyyy-MM-dd}\", __e0) }, __base)", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Key_duplicate_check_names_the_column_declared_with_ColumnName()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System.Collections.Immutable;
            using Sdp.Attributes;
            using Sdp.Table;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                [Key][ColumnName("item_id")] int Id,
                string Name);

            public sealed partial class FooTable : StaticDataTable<Foo>;
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var code = SourceGeneratorTestHelper.GetSingleTree(result, "FooTable.TableFactory.g.cs").ToString();
        Assert.Contains("__source, new string[] { \"item_id\" },", code);
        Assert.Contains("new global::Sdp.Csv.CsvSource(\"File\", \"Sheet\")", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Key_duplicate_check_writes_date_keys_in_the_declared_format()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System;
            using Sdp.Attributes;
            using Sdp.Table;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                [Key][DateTimeFormat("yyyy-MM-dd")] DateTime Day,
                string Name);

            public sealed partial class FooTable : StaticDataTable<Foo>;
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var code = SourceGeneratorTestHelper.GetSingleTree(result, "FooTable.TableFactory.g.cs").ToString();
        Assert.Contains("new string[] { string.Format(global::System.Globalization.CultureInfo.InvariantCulture, \"{0:yyyy-MM-dd}\", __r.Day) });", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[DateTimeFormat(\"yyyy-MM-dd\")] System.DateTime", "{__r.At:yyyy-MM-dd}")]
    [InlineData("[TimeSpanFormat(@\"hh\\:mm\")] System.TimeSpan", "{__r.At:hh\\\\:mm}")]
    public void Row_display_writes_date_and_time_keys_in_the_declared_format(string keyDeclaration, string expectedHole)
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            [Interval(nameof(Start), nameof(End))]
            public sealed partial record Foo(
                [Key] KEY At,
                int Start,
                int End);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source.Replace("KEY", keyDeclaration, StringComparison.Ordinal));

        var code = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs").ToString();
        Assert.Contains("Foo[At=" + expectedHole + "]", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Key_duplicate_check_stops_expanding_a_record_that_contains_itself()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            using Sdp.Table;
            namespace Test;

            public sealed partial record Node(int Id, Node? Parent);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                [Key] Node Key,
                string Name);

            public sealed partial class FooTable : StaticDataTable<Foo>;
            """;

        var result = SourceGeneratorTestHelper.Run(source);

        var code = SourceGeneratorTestHelper.GetSingleTree(result, "FooTable.TableFactory.g.cs").ToString();
        Assert.Contains("new string[] { \"Key.Id\", \"Key.Parent\" },", code);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Emits_dict_helper_for_FrozenDictionary_of_keyed_record()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System.Collections.Frozen;
            using Sdp.Attributes;
            namespace Test;

            public sealed partial record Item(
                [Key] int Id,
                string Name);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                [Length(2)] FrozenDictionary<int, Item> Items);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains("__MapDict_Items(headers, values, string.Empty)", code);
        Assert.Contains("\"Items[0]\"", code);
        Assert.Contains("__MapNested_1_Item(headers, values, __k0)", code);
        Assert.Contains("__MapNested_1_Item(headers, values, __k1)", code);
        Assert.Contains("dict.TryAdd(__v0.Id, __v0)", code);
        Assert.Contains("dict.TryAdd(__v1.Id, __v1)", code);
        Assert.Contains("global::Sdp.Csv.CsvMapperHelper.DuplicateDictionaryKey(__v0.Id, __base)", code);
        Assert.Contains("FrozenDictionary.ToFrozenDictionary(dict)", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Skips_emit_for_FrozenDictionary_when_value_record_lacks_Key()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System.Collections.Frozen;
            using Sdp.Attributes;
            namespace Test;

            public sealed partial record Item(int Id, string Name);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                [Length(2)] FrozenDictionary<int, Item> Items);
            """;

        var result = SourceGeneratorTestHelper.Run(source);
        Assert.Contains(result.Diagnostics, d => d.Id == "SDP0017" && d.Severity == DiagnosticSeverity.Error);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        Assert.Contains("global::Sdp.Csv.CsvMapperHelper.MapperNotSupported(", mapperTree.ToString());
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Skips_emit_for_FrozenDictionary_when_key_type_mismatches()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System.Collections.Frozen;
            using Sdp.Attributes;
            namespace Test;

            public sealed partial record Item(
                [Key] string Id,
                string Name);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(
                int Id,
                [Length(2)] FrozenDictionary<int, Item> Items);
            """;

        var result = SourceGeneratorTestHelper.Run(source);
        Assert.Contains(result.Diagnostics, d => d.Id == "SDP0018" && d.Severity == DiagnosticSeverity.Error);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        Assert.Contains("global::Sdp.Csv.CsvMapperHelper.MapperNotSupported(", mapperTree.ToString());
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Emits_collection_nested_inside_record()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System.Collections.Immutable;
            using Sdp.Attributes;
            namespace Test;

            public sealed partial record Inner(
                int X,
                [Length(2)] ImmutableArray<int> Tags);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(int Id, Inner Inner);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();

        // 중첩 레코드 안의 고정 길이 컬렉션도 basePath 기반으로 emit 된다.
        Assert.DoesNotContain("NotSupportedException", code);
        Assert.Contains("__MapArray_", code);
        Assert.Contains("basePath + \".\"", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    private TestOutputLogger<CsvMapperGeneratorCollectionTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<CsvMapperGeneratorCollectionTests>()
            is not TestOutputLogger<CsvMapperGeneratorCollectionTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
