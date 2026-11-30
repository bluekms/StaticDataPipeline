using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Sdp.SourceGenerator;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class IntervalDiagnosticsTests(ITestOutputHelper testOutputHelper)
{
    [Theory]
    [InlineData("[Interval(nameof(Start), nameof(End))]", "int Start, int End")]
    [InlineData("[Interval(nameof(Start), nameof(End), GroupBy = nameof(Kind))]", "string Kind, int Start, [NullString(\"\")] int? End")]
    [InlineData("[Interval(nameof(Start), nameof(End), EndInclusive = true, AllowGap = false)]", "long Start, long End")]
    [InlineData("[Interval(nameof(Start), nameof(End), AllowGap = false)]", "decimal Start, decimal End")]
    public void ValidDeclaration_ReportsNothing(string attribute, string parameters)
    {
        var logger = CreateLogger();

        var diagnostics = Run(attribute, parameters);

        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[Interval(\"Missing\", nameof(End))]", "int Start, int End", "Missing")]
    [InlineData("[Interval(nameof(Start), \"Missing\")]", "int Start, int End", "Missing")]
    [InlineData("[Interval(nameof(Start), nameof(End), GroupBy = \"Missing\")]", "int Start, int End", "Missing")]
    [InlineData("[Interval(nameof(Start), nameof(End))]", "int Start, [Ignore] int End", "End")]
    public void Reports_SDP0028_when_column_is_missing_or_ignored(string attribute, string parameters, string missingName)
    {
        var logger = CreateLogger();

        var diagnostics = Run(attribute, parameters);

        AssertSingle(diagnostics, SdpDiagnostics.IntervalColumnNotFound, "Test.Foo", missingName);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("int Start, long End", "int", "long")]
    [InlineData("[NullString(\"\")] int? Start, int End", "int?", "int")]
    [InlineData("string Start, string End", "string", "string")]
    public void Reports_SDP0029_when_bounds_are_not_ordered_columns_of_the_same_type(string parameters, string startType, string endType)
    {
        var logger = CreateLogger();

        var diagnostics = Run("[Interval(nameof(Start), nameof(End))]", parameters);

        AssertSingle(diagnostics, SdpDiagnostics.IntervalColumnTypeNotSupported, "Test.Foo", "Start", startType, "End", endType);
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[NullString(\"\")] int? Kind, int Start, int End")]
    [InlineData("[NullString(\"-\")] string? Kind, int Start, int End")]
    [InlineData("[Length(2)] System.Collections.Immutable.ImmutableArray<int> Kind, int Start, int End")]
    [InlineData("Span Kind, int Start, int End")]
    [InlineData("[NullString(\"\")] EventKey? Kind, int Start, int End")]
    public void Reports_SDP0030_when_GroupBy_is_nullable_or_collection(string parameters)
    {
        var logger = CreateLogger();

        var diagnostics = Run("[Interval(nameof(Start), nameof(End), GroupBy = nameof(Kind))]", parameters);

        AssertSingle(diagnostics, SdpDiagnostics.IntervalGroupByNotSupported, "Test.Foo", "Kind");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0031_when_inclusive_end_without_gap_is_not_integer()
    {
        var logger = CreateLogger();

        var diagnostics = Run("[Interval(nameof(Start), nameof(End), EndInclusive = true, AllowGap = false)]", "decimal Start, decimal End");

        AssertSingle(diagnostics, SdpDiagnostics.IntervalInclusiveGapRequiresInteger, "Test.Foo", "decimal");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0032_when_start_and_end_are_the_same_column()
    {
        var logger = CreateLogger();

        var diagnostics = Run("[Interval(nameof(Start), nameof(Start))]", "int Start, int End");

        AssertSingle(diagnostics, SdpDiagnostics.IntervalColumnsMustDiffer, "Test.Foo", "Start");
        Assert.Empty(logger.Logs);
    }

    [Theory]
    [InlineData("[Interval(nameof(Start), nameof(End), EndInclusive = true)]", "Grade Start, Grade End")]
    [InlineData("[Interval(nameof(Start), nameof(End), GroupBy = nameof(Kind))]", "EventKey Kind, int Start, int End")]
    [InlineData("[Interval(nameof(Start), nameof(End), GroupBy = nameof(Kind))]", "Grade Kind, int Start, int End")]
    [InlineData("[Interval(nameof(Start), nameof(End), GroupBy = nameof(Kind))]", "string Kind, int Start, int End")]
    public void EnumBoundsAndBrandingGroupBy_ReportNothing(string attribute, string parameters)
    {
        var logger = CreateLogger();

        var diagnostics = Run(attribute, parameters);

        Assert.Empty(diagnostics);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0031_when_inclusive_end_without_gap_is_enum()
    {
        var logger = CreateLogger();

        var diagnostics = Run(
            "[Interval(nameof(Start), nameof(End), EndInclusive = true, AllowGap = false)]",
            "Grade Start, Grade End");

        AssertSingle(diagnostics, SdpDiagnostics.IntervalInclusiveGapRequiresInteger, "Test.Foo", "Test.Grade");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void InvalidDeclaration_StillCompilesTheTableThatCallsTheCheck()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using System.Collections.Immutable;
            using Sdp.Attributes;
            using Sdp.Table;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            [Interval(nameof(Start), "Missing")]
            public sealed partial record Foo([Key] int Id, int Start, int End);

            public sealed partial class FooTable(ImmutableArray<Foo> records)
                : StaticDataTable<Foo>(records);
            """;

        var output = SourceGeneratorTestHelper.RunWithFinal(source);

        var diagnostics = output.Run.Results.SelectMany(r => r.Diagnostics).ToList();
        var diagnostic = Assert.Single(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal(SdpDiagnostics.IntervalColumnNotFound.Id, diagnostic.Id);
        Assert.Empty(SourceGeneratorTestHelper.GetCompilationErrors(output.Final));
        Assert.Empty(logger.Logs);
    }

    private static List<Diagnostic> Run(string attribute, string parameters)
    {
        var source = $$"""
            using Sdp.Attributes;
            namespace Test;

            public enum Grade
            {
                S,
                A,
                B,
            }

            public record struct EventKey(int Value);

            public sealed partial record Span(int From, int To);

            [StaticDataRecord("File", "Sheet")]
            {{attribute}}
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

    private TestOutputLogger<IntervalDiagnosticsTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<IntervalDiagnosticsTests>() is not TestOutputLogger<IntervalDiagnosticsTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
