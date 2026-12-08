using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

// StaticDataManager 선언 형태 오류는 조용히 생성이 누락되면 미구현 추상 멤버(CS0534)만 남으므로,
// 전용 진단(SDP0218/SDP0219)이 Error 로 보고되는지 잠근다.
public class TableSetDiagnosticsTests(ITestOutputHelper testOutputHelper)
{
    // language=C#
    private const string Header = """
        using Microsoft.Extensions.Logging;
        using Sdp.Attributes;
        using Sdp.Manager;
        using Sdp.Table;
        using Sdp.View;
        using System.Collections.Immutable;

        namespace Test;

        [StaticDataRecord("F", "S")]
        public sealed partial record Rec(int Id);

        public sealed partial class RecTable(ImmutableArray<Rec> records)
            : StaticDataTable<Rec>(records);

        """;

    [Fact]
    public void Reports_SDP0218_when_manager_passes_TableSet_type_parameter_through()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            public partial class MidManager<TTableSet>(ILogger logger)
                : StaticDataManager<TTableSet>(logger)
                where TTableSet : class;
            """;

        var diagnostics = SourceGeneratorTestHelper.Run(Header + source).Results.SelectMany(r => r.Diagnostics).ToList();
        var diagnostic = Assert.Single(diagnostics, d => d.Id == "SDP0218");
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0218_when_manager_passes_ViewSet_type_parameter_through()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            public partial class GenManager(ILogger logger)
                : StaticDataManager<GenManager.TableSet>(logger)
            {
                public sealed partial record TableSet(RecTable Recs);
            }

            public partial class MidViewManager<TViewSet>(ILogger logger)
                : StaticDataManager<GenManager.TableSet, TViewSet>(logger)
                where TViewSet : class;
            """;

        var diagnostics = SourceGeneratorTestHelper.Run(Header + source).Results.SelectMany(r => r.Diagnostics).ToList();
        var diagnostic = Assert.Single(diagnostics, d => d.Id == "SDP0218");
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0219_when_manager_is_not_partial()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            public sealed class GenManager(ILogger logger)
                : StaticDataManager<GenManager.TableSet>(logger)
            {
                public sealed partial record TableSet(RecTable Recs);
            }
            """;

        var diagnostics = SourceGeneratorTestHelper.Run(Header + source).Results.SelectMany(r => r.Diagnostics).ToList();
        Assert.Contains(diagnostics, d => d.Id == "SDP0219" && d.Severity == DiagnosticSeverity.Error);
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Does_not_report_SDP0219_when_manager_is_partial()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            public sealed partial class GenManager(ILogger logger)
                : StaticDataManager<GenManager.TableSet>(logger)
            {
                public sealed partial record TableSet(RecTable Recs);
            }
            """;

        var diagnostics = SourceGeneratorTestHelper.Run(Header + source).Results.SelectMany(r => r.Diagnostics).ToList();
        Assert.DoesNotContain(diagnostics, d => d.Id == "SDP0219");
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0231_when_tableset_parameter_is_nullable()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            public sealed partial class GenManager(ILogger logger)
                : StaticDataManager<GenManager.TableSet>(logger)
            {
                public sealed partial record TableSet(RecTable? Recs);
            }
            """;

        var results = SourceGeneratorTestHelper.Run(Header + source).Results;
        var diagnostics = results.SelectMany(r => r.Diagnostics).ToList();
        var generatedHintNames = results
            .SelectMany(r => r.GeneratedSources)
            .Select(s => s.HintName)
            .ToList();

        var diagnostic = Assert.Single(diagnostics, d => d.Id == "SDP0231");
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains("'Recs'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain(generatedHintNames, x => x.EndsWith(".TableSetLoader.g.cs", StringComparison.Ordinal));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Reports_SDP0231_for_each_nullable_tableset_parameter()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            public sealed partial class SomeView(GenManager.TableSet tables)
                : StaticDataView<GenManager.TableSet>(tables);

            public sealed partial class GenManager(ILogger logger)
                : StaticDataManager<GenManager.TableSet, GenManager.ViewSet>(logger)
            {
                public sealed partial record TableSet(RecTable? First, RecTable Second, RecTable? Third);
                public sealed partial record ViewSet(SomeView V);
            }
            """;

        var diagnostics = SourceGeneratorTestHelper.Run(Header + source).Results.SelectMany(r => r.Diagnostics).ToList();
        var reportedParameters = diagnostics
            .Where(d => d.Id == "SDP0231")
            .Select(d => d.GetMessage(CultureInfo.InvariantCulture))
            .ToList();

        Assert.Equal(2, reportedParameters.Count);
        Assert.Contains(reportedParameters, x => x.Contains("'First'", StringComparison.Ordinal));
        Assert.Contains(reportedParameters, x => x.Contains("'Third'", StringComparison.Ordinal));
        Assert.Empty(logger.Logs);
    }

    [Fact]
    public void Does_not_report_SDP0231_when_nullable_parameter_is_not_a_table()
    {
        var logger = CreateLogger();

        // language=C#
        const string source = """
            public sealed partial class GenManager(ILogger logger)
                : StaticDataManager<GenManager.TableSet>(logger)
            {
                public sealed partial record TableSet(RecTable Recs, string? Note);
            }
            """;

        var diagnostics = SourceGeneratorTestHelper.Run(Header + source).Results.SelectMany(r => r.Diagnostics).ToList();
        Assert.Contains(diagnostics, d => d.Id == "SDP0213");
        Assert.DoesNotContain(diagnostics, d => d.Id == "SDP0231");
        Assert.Empty(logger.Logs);
    }

    private TestOutputLogger<TableSetDiagnosticsTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<TableSetDiagnosticsTests>()
            is not TestOutputLogger<TableSetDiagnosticsTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
