using System.Globalization;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

public class CsvMapperGeneratorSealedTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void Reports_SDP0035_when_record_is_not_sealed()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public partial record Foo(int Id);
            """;

        var result = SourceGeneratorTestHelper.Run(source);
        var diagnostics = result.Results.SelectMany(r => r.Diagnostics).ToList();
        var diagnostic = Assert.Single(diagnostics, d => d.Id == "SDP0035");
        Assert.Contains("Test.Foo", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Does_not_report_when_record_is_sealed()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public sealed partial record Foo(int Id);
            """;

        var result = SourceGeneratorTestHelper.Run(source);
        var diagnostics = result.Results.SelectMany(r => r.Diagnostics).ToList();
        Assert.DoesNotContain(diagnostics, d => d.Id == "SDP0035");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Does_not_report_when_another_partial_declaration_is_sealed()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public partial record Foo(int Id);

            public sealed partial record Foo;
            """;

        var result = SourceGeneratorTestHelper.Run(source);
        var diagnostics = result.Results.SelectMany(r => r.Diagnostics).ToList();
        Assert.DoesNotContain(diagnostics, d => d.Id == "SDP0035");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0001_and_SDP0035_together_when_record_is_neither_partial_nor_sealed()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            using Sdp.Attributes;
            namespace Test;

            [StaticDataRecord("File", "Sheet")]
            public record Foo(int Id);
            """;

        var result = SourceGeneratorTestHelper.Run(source);
        var diagnostics = result.Results.SelectMany(r => r.Diagnostics).ToList();
        Assert.Contains(diagnostics, d => d.Id == "SDP0001");
        Assert.Contains(diagnostics, d => d.Id == "SDP0035");
        Assert.Empty(logger.Logs);
    }

    private TestOutputLogger<CsvMapperGeneratorSealedTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<CsvMapperGeneratorSealedTests>()
            is not TestOutputLogger<CsvMapperGeneratorSealedTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
