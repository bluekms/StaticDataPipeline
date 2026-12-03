using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class CsvMapperGeneratorNestedTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void Emits_nested_helper_for_record_parameter()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            public sealed partial record Address(
                [ColumnName("도시")] string City,
                string Detail);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record School(
                int Id,
                string Name,
                Address Address);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains("__MapNested_1_Address(headers, values, \"Address\")", code);
        Assert.Contains("private static global::Test.Address __MapNested_1_Address(", code);
        Assert.Contains("basePath + \".\" + \"도시\"", code);
        Assert.Contains("basePath + \".\" + \"Detail\"", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Emits_one_helper_per_nested_record_type_even_with_multiple_uses()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            public sealed partial record Address(string City, string Detail);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record School(
                int Id,
                Address Home,
                Address Office);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();

        var helperMatches = Regex.Matches(
            code,
            @"private\s+static\s+global::Test\.Address\s+__MapNested_1_Address\(");
        Assert.Single(helperMatches);

        Assert.Contains("__MapNested_1_Address(headers, values, \"Home\")", code);
        Assert.Contains("__MapNested_1_Address(headers, values, \"Office\")", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Emits_recursive_nested_helpers_for_two_levels()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            public sealed partial record Coords(double Lat, double Lng);

            public sealed partial record Address(string City, Coords Coords);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record School(int Id, Address Address);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains("__MapNested_1_Address", code);
        Assert.Contains("__MapNested_2_Coords", code);
        Assert.Contains("__MapNested_2_Coords(headers, values, basePath + \".\" + \"Coords\")", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Handles_nullable_NullString_inside_nested_record()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            public sealed partial record ContactInfo(
                string Email,
                [NullString("")] string? Phone);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Person(int Id, ContactInfo Contact);
            """;

        var (result, final) = SourceGeneratorTestHelper.RunWithFinal(source);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        var code = mapperTree.ToString();
        Assert.Contains("__MapNested_1_ContactInfo", code);
        Assert.Contains("private static string? __MapNullable_1_ContactInfo_Phone(string value, string column)", code);

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(final);
        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Empty Slot", "Slot")]
    [InlineData("[Length(2)] ImmutableArray<Empty> Slots", "Slots")]
    [InlineData("[Length(2)] FrozenSet<Empty> Slots", "Slots")]
    [InlineData("[Length(2)] FrozenDictionary<int, Empty> Slots", "Slots")]
    [InlineData("Holder Holder", "Holder.Inner")]
    [InlineData("AllIgnored Slot", "Slot", "Test.AllIgnored")]
    [InlineData("[Length(2)] FrozenDictionary<int, AllIgnored> Slots", "Slots", "Test.AllIgnored")]
    public void Reports_record_without_parameters_used_as_parameter_type(
        string parameter,
        string path,
        string emptyRecordName = "Test.Empty")
    {
        // language=C#
        const string template = """
            using System.Collections.Frozen;
            using System.Collections.Immutable;
            using Sdp.Attributes;
            namespace Test;

            public sealed record Empty();

            public sealed record AllIgnored([Ignore] int Memo);

            public sealed record Holder(int Count, Empty Inner);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Person(int Id, __PARAMETER__);
            """;
        var source = template.Replace("__PARAMETER__", parameter, StringComparison.Ordinal);

        var result = SourceGeneratorTestHelper.Run(source);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("SDP0033", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        var message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
        Assert.Contains("'Test.Person'", message, StringComparison.Ordinal);
        Assert.Contains("'" + path + "'", message, StringComparison.Ordinal);
        Assert.Contains("'" + emptyRecordName + "'", message, StringComparison.Ordinal);

        var mapperTree = SourceGeneratorTestHelper.GetSingleTree(result, "CsvMapper.g.cs");
        Assert.Contains("global::Sdp.Csv.CsvMapperHelper.MapperNotSupported(", mapperTree.ToString(), StringComparison.Ordinal);
    }

    private TestOutputLogger<CsvMapperGeneratorNestedTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<CsvMapperGeneratorNestedTests>()
            is not TestOutputLogger<CsvMapperGeneratorNestedTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
