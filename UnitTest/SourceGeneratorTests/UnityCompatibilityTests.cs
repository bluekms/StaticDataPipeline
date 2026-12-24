using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.Logging;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.SourceGeneratorTests;

// 유니티 소비자 프로젝트는 C# 9 수준이다. 생성 코드(매퍼·테이블 팩토리·TableSet 로더·
// StaticDataManager 브리지·뷰 팩토리·ViewSet 빌더)가 C# 9 문법만 사용하는지를 컴파일 게이트로 검증한다.
public class UnityCompatibilityTests(ITestOutputHelper testOutputHelper)
{
    [Fact]
    public void Generated_code_compiles_under_csharp9()
    {
        var logger = CreateLogger();

        // 소비자 코드도 C# 9 문법으로 작성한다 (block namespace, primary constructor 미사용).
        // language=C#
        const string source = """
            using System.Collections.Frozen;
            using System.Collections.Immutable;
            using Microsoft.Extensions.Logging;
            using Sdp.Attributes;
            using Sdp.Manager;
            using Sdp.Table;
            using Sdp.View;

            namespace Test
            {
                public sealed partial record Address(string City, string Detail);

                public sealed partial record Route(int Id, ImmutableArray<int> Stops);

                [StaticDataRecord("File", "Events")]
                public sealed partial record EventRecord([Key] int Id, string Name, Address Where, ImmutableArray<int> Tags, FrozenSet<Route> Routes);

                [StaticDataRecord("File", "Items")]
                public sealed partial record ItemRecord(
                    [Key] int Id,
                    [ForeignKey("Events", "Id")] int EventId,
                    string Name);

                public enum Grade : byte
                {
                    S,
                    A,
                    B,
                }

                public sealed partial record SeasonKey(int Value);

                [StaticDataRecord("File", "Periods")]
                [Interval(nameof(StartAt), nameof(EndAt), GroupBy = nameof(Season))]
                public sealed partial record PeriodRecord(
                    [Key] int Id,
                    SeasonKey Season,
                    [DateTimeFormat("yyyy-MM-dd")] System.DateTime StartAt,
                    [DateTimeFormat("yyyy-MM-dd")] [NullString("")] System.DateTime? EndAt);

                [StaticDataRecord("File", "Bands")]
                [Interval(nameof(From), nameof(To), EndInclusive = true)]
                public sealed partial record BandRecord([Key] int Id, Grade From, [NullString("")] Grade? To);

                [StaticDataRecord("File", "Exp")]
                [Interval(nameof(StartExp), nameof(MaxExp), EndInclusive = true, AllowGap = false)]
                public sealed partial record ExpRecord([Key] int Level, long StartExp, long MaxExp);

                public partial class PeriodTable : StaticDataTable<PeriodRecord>
                {
                }

                public partial class BandTable : StaticDataTable<BandRecord>
                {
                }

                public partial class ExpTable : StaticDataTable<ExpRecord>
                {
                }

                public partial class EventTable : StaticDataTable<EventRecord>
                {
                }

                public partial class ItemTable : StaticDataTable<ItemRecord>
                {
                }

                public partial class EventView : StaticDataView<GameStaticData.TableSet>
                {
                    public EventView(GameStaticData.TableSet tables)
                        : base(tables)
                    {
                    }
                }

                public partial class GameStaticData : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>
                {
                    public GameStaticData(ILogger logger)
                        : base(logger)
                    {
                    }

                    public sealed partial record TableSet(
                        EventTable Events,
                        ItemTable Items,
                        PeriodTable Periods,
                        BandTable Bands,
                        ExpTable Exp);

                    public sealed partial record ViewSet(EventView Event);
                }
            }
            """;

        var output = SourceGeneratorTestHelper.RunWithFinal(source, LanguageVersion.CSharp9);
        var diagnostics = output.Run.Results.SelectMany(r => r.Diagnostics).ToList();
        Assert.DoesNotContain(diagnostics, d => d.Id.StartsWith("SDP", StringComparison.Ordinal));

        var errors = SourceGeneratorTestHelper.GetCompilationErrors(output.Final);
        foreach (var error in errors)
        {
        }

        Assert.Empty(errors);
        Assert.Empty(logger.Logs);
    }

    private TestOutputLogger<UnityCompatibilityTests> CreateLogger()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<UnityCompatibilityTests>()
            is not TestOutputLogger<UnityCompatibilityTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        return logger;
    }
}
