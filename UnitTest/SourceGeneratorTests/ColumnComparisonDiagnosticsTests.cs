using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Sdp.SourceGenerator;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class ColumnComparisonDiagnosticsTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void ValidComparison_ReportsNothing()
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters("int Min, [GreaterThanOrEqual(nameof(Min))] int Max");

        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NullableAndNonNullableOfSameType_ReportsNothing()
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters("int Min, [NullString(\"\")] [GreaterThan(nameof(Min))] int? Max");

        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[LessThanOrEqual(nameof(Max))] int Min, [GreaterThanOrEqual(nameof(Min))] int Max", "GreaterThanOrEqual", "LessThanOrEqual")]
    [InlineData("[LessThan(nameof(Max))] int Min, [GreaterThan(nameof(Min))] int Max", "GreaterThan", "LessThan")]
    [InlineData("[GreaterThan(nameof(Max))] int Min, [LessThan(nameof(Min))] int Max", "LessThan", "GreaterThan")]
    public void Warns_SDP0027_when_both_columns_declare_the_same_comparison(
        string parameters,
        string kind,
        string earlierKind)
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters(parameters);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(SdpDiagnostics.ComparisonDeclaredOnBothColumns.Id, diagnostic.Id);
        var format = SdpDiagnostics.ComparisonDeclaredOnBothColumns.MessageFormat.ToString(CultureInfo.InvariantCulture);
        var expected = string.Format(CultureInfo.InvariantCulture, format, "Test.Foo", "Max", kind, "Min", earlierKind);
        Assert.Equal(expected, diagnostic.GetMessage(CultureInfo.InvariantCulture));
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[LessThan(nameof(Max))] int Min, [GreaterThanOrEqual(nameof(Min))] int Max")]
    [InlineData("int Min, int Max, [GreaterThanOrEqual(nameof(Min))] [LessThanOrEqual(nameof(Max))] int Value")]
    [InlineData("[LessThanOrEqual(nameof(Max))] int Low, [LessThanOrEqual(nameof(Max))] int Middle, int Max")]
    public void ComparisonsThatAreNotTheSame_ReportNothing(string parameters)
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters(parameters);

        Assert.Empty(diagnostics);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void SameComparisonOnIgnoredColumn_ReportsOnlyTheError()
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters("[LessThan(nameof(Max))] int Min, [GreaterThan(nameof(Min))] [Ignore] int Max");

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(SdpDiagnostics.ComparisonColumnNotComparable.Id, diagnostic.Id);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("Grade Best, [GreaterThanOrEqual(nameof(Best))] Grade Worst")]
    [InlineData("Grade Best, [NullString(\"\")] [GreaterThan(nameof(Best))] Grade? Worst")]
    public void EnumColumnsOfSameEnum_ReportNothing(string parameters)
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters(parameters);

        Assert.Empty(diagnostics);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0024_when_enums_differ()
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters("Grade Min, [LessThan(nameof(Min))] Tier Max");

        AssertSingle(diagnostics, SdpDiagnostics.ComparisonColumnTypeMismatch, "Test.Foo", "Max", "LessThan", "Min", "Test.Grade", "Test.Tier");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0023_when_compared_column_is_not_in_the_record()
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters("int Min, [GreaterThan(\"Missing\")] int Max");

        AssertSingle(diagnostics, SdpDiagnostics.ComparisonColumnNotFound, "Test.Foo", "Max", "GreaterThan", "Missing");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0024_when_types_differ()
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters("int Min, [LessThan(nameof(Min))] long Max");

        AssertSingle(diagnostics, SdpDiagnostics.ComparisonColumnTypeMismatch, "Test.Foo", "Max", "LessThan", "Min", "int", "long");
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[Length(2)] System.Collections.Immutable.ImmutableArray<int> Others")]
    [InlineData("[Ignore] int Others")]
    public void Reports_SDP0025_when_compared_column_is_collection_or_ignored(string otherDeclaration)
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters(otherDeclaration + ", [GreaterThan(nameof(Others))] int Max");

        AssertSingle(diagnostics, SdpDiagnostics.ComparisonColumnNotComparable, "Test.Foo", "Max", "GreaterThan", "Others");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0026_when_column_refers_to_itself()
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters("int Min, [LessThanOrEqual(nameof(Max))] int Max");

        AssertSingle(diagnostics, SdpDiagnostics.ComparisonColumnIsSelf, "Test.Foo", "Max", "LessThanOrEqual");
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("string Min, [GreaterThan(nameof(Min))] string Max", "string")]
    [InlineData("bool Min, [GreaterThan(nameof(Min))] bool Max", "bool")]
    [InlineData("System.Guid Min, [GreaterThan(nameof(Min))] System.Guid Max", "System.Guid")]
    [InlineData("MapId Min, [GreaterThan(nameof(Min))] MapId Max", "Test.MapId")]
    [InlineData("Span Min, [GreaterThan(nameof(Min))] Span Max", "Test.Span")]
    [InlineData("int Min, [SingleColumnCollection(\",\")] [GreaterThan(nameof(Min))] System.Collections.Immutable.ImmutableArray<int> Max", "System.Collections.Immutable.ImmutableArray<int>")]
    public void Reports_SDP0016_when_attribute_is_on_unordered_or_collection_type(string parameters, string expectedType)
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters(parameters);

        AssertSingle(diagnostics, SdpDiagnostics.AttributeNotApplicable, "Test.Foo", "Max", "GreaterThan", expectedType);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0020_when_argument_is_null()
    {
        var logger = CreateLogger();

        var diagnostics = RunWithParameters("int Min, [GreaterThan(null!)] int Max");

        AssertSingle(diagnostics, SdpDiagnostics.AttributeArgumentMustNotBeNull, "Test.Foo", "Max", "GreaterThan");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void NestedRecord_CannotReferToOuterColumn()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            public sealed partial record Span(int From, [GreaterThan("Id")] int To);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(int Id, Span Span);
            """;

        var result = SourceGeneratorTestHelper.Run(source);
        var diagnostics = result.Results.SelectMany(r => r.Diagnostics).ToList();

        AssertSingle(diagnostics, SdpDiagnostics.ComparisonColumnNotFound, "Test.Foo", "Span.To", "GreaterThan", "Id");
        Assert.Empty(logger.Logs);
    }

    private static List<Diagnostic> RunWithParameters(string parameters)
    {
        // language=C#
        var source = $$"""
            using Sdp.Attributes;
            namespace Test;

            public enum Grade
            {
                S,
                A,
                B,
            }

            public enum Tier
            {
                Low,
                High,
            }

            public record struct MapId(int Value);

            public sealed partial record Span(int From, int To);

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo({{parameters}});
            """;

        var result = SourceGeneratorTestHelper.Run(source);

        return result.Results.SelectMany(r => r.Diagnostics).ToList();
    }

    private static void AssertSingle(List<Diagnostic> diagnostics, DiagnosticDescriptor descriptor, params object[] arguments)
    {
        var diagnostic = Assert.Single(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal(descriptor.Id, diagnostic.Id);

        var format = descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture);
        var expected = string.Format(CultureInfo.InvariantCulture, format, arguments);
        Assert.Equal(expected, diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    private TestOutputLogger<ColumnComparisonDiagnosticsTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<ColumnComparisonDiagnosticsTests>() is not TestOutputLogger<ColumnComparisonDiagnosticsTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
