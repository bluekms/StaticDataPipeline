using System.Collections.Immutable;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;
using SdpMessages = Sdp.Resources.Messages;

namespace UnitTest.StaticDataTests;

public partial class IntervalOnLoadTests
{
    private const string EventsFile = "Events.Sheet1.csv";
    private const string ExpFile = "Exp.Sheet1.csv";
    private const string ScoreFile = "Score.Sheet1.csv";
    private const string BandsFile = "Bands.Sheet1.csv";
    private const string PeriodsFile = "Periods.Sheet1.csv";
    private const string TiersFile = "Tiers.Sheet1.csv";

    [StaticDataRecord("Events", "Sheet1")]
    [Interval(nameof(StartAt), nameof(EndAt), GroupBy = nameof(EventGroup))]
    private sealed partial record EventRecord(
        [Key] int Id,
        int EventGroup,
        [DateTimeFormat("yyyy-MM-dd")] DateTime StartAt,
        [DateTimeFormat("yyyy-MM-dd")] [NullString("")] DateTime? EndAt,
        bool IsHidden);

    [StaticDataRecord("Exp", "Sheet1")]
    [Interval(nameof(StartExp), nameof(MaxExp), EndInclusive = true, AllowGap = false)]
    private sealed partial record ExpRecord([Key] int Level, long StartExp, long MaxExp);

    [StaticDataRecord("Score", "Sheet1")]
    [Interval(nameof(From), nameof(To), AllowGap = false)]
    private sealed partial record ScoreRecord(decimal From, decimal To, string Grade);

    private sealed partial class EventTable(ImmutableArray<EventRecord> records)
        : StaticDataTable<EventRecord>(records.Where(x => !x.IsHidden).ToImmutableArray());

    private sealed partial class ExpTable(ImmutableArray<ExpRecord> records)
        : StaticDataTable<ExpRecord>(records);

    private sealed partial class ScoreTable(ImmutableArray<ScoreRecord> records)
        : StaticDataTable<ScoreRecord>(records);

    private sealed partial class EventStaticData(ILogger logger)
        : StaticDataManager<EventStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(EventTable Events);
    }

    private sealed partial class ExpStaticData(ILogger logger)
        : StaticDataManager<ExpStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(ExpTable Exp);
    }

    private sealed partial class ScoreStaticData(ILogger logger)
        : StaticDataManager<ScoreStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(ScoreTable Score);
    }

    // 이름의 글자 순서로 견주는 구현이면 실패하도록, 선언 순서(S, A, B)가 사전 순서(A, B, S)와 다른 enum 을 쓴다.
    private enum Grade
    {
        S,
        A,
        B,
    }

    [StaticDataRecord("Bands", "Sheet1")]
    [Interval(nameof(From), nameof(To), EndInclusive = true)]
    private sealed partial record BandRecord([Key] int Id, Grade From, Grade To);

    private sealed partial class BandTable(ImmutableArray<BandRecord> records)
        : StaticDataTable<BandRecord>(records);

    private sealed partial class BandStaticData(ILogger logger)
        : StaticDataManager<BandStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(BandTable Bands);
    }

    private enum Tier : byte
    {
        Low,
        Middle,
        High,
    }

    [StaticDataRecord("Tiers", "Sheet1")]
    [Interval(nameof(From), nameof(To))]
    private sealed partial record TierRecord([Key] int Id, Tier From, [NullString("")] Tier? To);

    private sealed partial class TierTable(ImmutableArray<TierRecord> records)
        : StaticDataTable<TierRecord>(records);

    private sealed partial class TierStaticData(ILogger logger)
        : StaticDataManager<TierStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(TierTable Tiers);
    }

    private record struct EventKey(int Value);

    [StaticDataRecord("Periods", "Sheet1")]
    [Interval(nameof(Start), nameof(End), GroupBy = nameof(Event))]
    private sealed partial record PeriodRecord([Key] int Id, EventKey Event, int Start, int End);

    private sealed partial class PeriodTable(ImmutableArray<PeriodRecord> records)
        : StaticDataTable<PeriodRecord>(records);

    private sealed partial class PeriodStaticData(ILogger logger)
        : StaticDataManager<PeriodStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(PeriodTable Periods);
    }

    private sealed partial class AllEventTable(ImmutableArray<EventRecord> records)
        : StaticDataTable<EventRecord>(records);

    private sealed partial class TwoEventTablesStaticData(ILogger logger)
        : StaticDataManager<TwoEventTablesStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(EventTable Events, AllEventTable AllEvents);
    }

    [Fact]
    public async Task EnumBounds_AreComparedByUnderlyingValue()
    {
        var csv =
            """
            Id,From,To
            1,S,A
            2,B,B
            """;
        using var dir = new CsvTestDirectory();
        dir.Write(BandsFile, csv);
        var staticData = new BandStaticData(NullLogger.Instance);

        await staticData.LoadAsync(dir.Path);

        Assert.Equal(2, staticData.Current.Bands.Records.Length);
    }

    [Fact]
    public async Task EnumBounds_Overlap_FailsShowingUnderlyingValues()
    {
        var csv =
            """
            Id,From,To
            1,S,B
            2,A,B
            """;
        using var dir = new CsvTestDirectory();
        dir.Write(BandsFile, csv);
        var staticData = new BandStaticData(NullLogger.Instance);

        var exception = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var expected = Message(
            SdpMessages.Composite.IntervalOverlap,
            BandsFile,
            "BandRecord[Id=1]",
            "To",
            "B=2",
            "BandRecord[Id=2]",
            "From",
            "A=1");
        Assert.Equal(expected, Assert.Single(exception.InnerExceptions).Message);
    }

    [Fact]
    public async Task EnumBounds_StartAfterEnd_FailsShowingUnderlyingValues()
    {
        var csv =
            """
            Id,From,To
            1,B,S
            """;
        using var dir = new CsvTestDirectory();
        dir.Write(BandsFile, csv);
        var staticData = new BandStaticData(NullLogger.Instance);

        var exception = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var expected = Message(SdpMessages.Composite.IntervalStartAfterEnd, BandsFile, "BandRecord[Id=1]", "From", "B=2", "To", "S=0");
        Assert.Equal(expected, Assert.Single(exception.InnerExceptions).Message);
    }

    [Theory]
    [InlineData("Low,Middle", "Middle,", true)]
    [InlineData("Low,", "High,", false)]
    public async Task NullableEnumEnd_IsAnOpenEndedInterval(string first, string second, bool isValid)
    {
        var csv = "Id,From,To\n1," + first + "\n2," + second;
        using var dir = new CsvTestDirectory();
        dir.Write(TiersFile, csv);
        var staticData = new TierStaticData(NullLogger.Instance);

        if (isValid)
        {
            await staticData.LoadAsync(dir.Path);
            Assert.Equal(2, staticData.Current.Tiers.Records.Length);
        }
        else
        {
            var exception = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));
            var expected = Message(
                SdpMessages.Composite.IntervalOverlapAfterOpenEnd,
                TiersFile,
                "TierRecord[Id=1]",
                "To",
                "TierRecord[Id=2]",
                "From",
                "High=2");
            Assert.Equal(expected, Assert.Single(exception.InnerExceptions).Message);
        }
    }

    [Theory]
    [InlineData("7", true)]
    [InlineData("8", false)]
    public async Task BrandingGroupBy_GroupsRowsOfTheSameId(string secondEvent, bool isOverlap)
    {
        var csv = "Id,Event,Start,End\n1,7,1,10\n2," + secondEvent + ",5,15";
        using var dir = new CsvTestDirectory();
        dir.Write(PeriodsFile, csv);
        var staticData = new PeriodStaticData(NullLogger.Instance);

        if (isOverlap)
        {
            var exception = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));
            var expected = Message(
                SdpMessages.Composite.IntervalOverlap,
                PeriodsFile,
                "PeriodRecord[Id=1]",
                "End",
                "10",
                "PeriodRecord[Id=2]",
                "Start",
                "5");
            Assert.Equal(expected, Assert.Single(exception.InnerExceptions).Message);
        }
        else
        {
            await staticData.LoadAsync(dir.Path);
            Assert.Equal(2, staticData.Current.Periods.Records.Length);
        }
    }

    [Fact]
    public async Task TwoTablesReadingTheSameCsv_ReportTheOverlapOnce()
    {
        var csv =
            """
            Id,EventGroup,StartAt,EndAt,IsHidden
            1,1,2026-01-01,2026-02-01,false
            2,1,2026-01-15,2026-03-01,false
            """;
        using var dir = new CsvTestDirectory();
        dir.Write(EventsFile, csv);
        var staticData = new TwoEventTablesStaticData(NullLogger.Instance);

        var exception = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        Assert.Single(exception.InnerExceptions);
    }

    [Fact]
    public async Task IntervalsThatOnlyTouch_Load_EvenWhenRowsAreOutOfOrder()
    {
        var csv =
            """
            Id,EventGroup,StartAt,EndAt,IsHidden
            2,1,2026-02-01,,false
            1,1,2026-01-01,2026-02-01,false
            3,2,2026-01-15,2026-03-01,false
            """;

        var staticData = await LoadEvents(csv);

        Assert.Equal(3, staticData.Current.Events.Records.Length);
    }

    [Fact]
    public async Task OverlapInTheSameGroup_Fails()
    {
        var csv =
            """
            Id,EventGroup,StartAt,EndAt,IsHidden
            1,1,2026-01-01,2026-02-01,false
            2,1,2026-01-15,2026-03-01,false
            """;

        var message = await LoadEventsFailure(csv);

        var expected = Message(
            SdpMessages.Composite.IntervalOverlap,
            EventsFile,
            "EventRecord[Id=1]",
            "EndAt",
            "2026-02-01",
            "EventRecord[Id=2]",
            "StartAt",
            "2026-01-15");
        Assert.Equal(expected, message);
    }

    [Fact]
    public async Task RowStartingAfterAnOpenEndedInterval_Fails()
    {
        var csv =
            """
            Id,EventGroup,StartAt,EndAt,IsHidden
            1,1,2026-01-01,,false
            2,1,2026-03-01,2026-04-01,false
            """;

        var message = await LoadEventsFailure(csv);

        var expected = Message(
            SdpMessages.Composite.IntervalOverlapAfterOpenEnd,
            EventsFile,
            "EventRecord[Id=1]",
            "EndAt",
            "EventRecord[Id=2]",
            "StartAt",
            "2026-03-01");
        Assert.Equal(expected, message);
    }

    [Fact]
    public async Task StartAfterEnd_Fails()
    {
        var csv =
            """
            Id,EventGroup,StartAt,EndAt,IsHidden
            1,1,2026-02-01,2026-01-01,false
            """;

        var message = await LoadEventsFailure(csv);

        var expected = Message(
            SdpMessages.Composite.IntervalStartAfterEnd,
            EventsFile,
            "EventRecord[Id=1]",
            "StartAt",
            "2026-02-01",
            "EndAt",
            "2026-01-01");
        Assert.Equal(expected, message);
    }

    [Fact]
    public async Task RowsTheTableFiltersOut_AreCheckedLikeTheExtractor()
    {
        var csv =
            """
            Id,EventGroup,StartAt,EndAt,IsHidden
            1,1,2026-01-01,2026-02-01,false
            2,1,2026-01-15,2026-03-01,true
            """;

        var message = await LoadEventsFailure(csv);

        var expected = Message(
            SdpMessages.Composite.IntervalOverlap,
            EventsFile,
            "EventRecord[Id=1]",
            "EndAt",
            "2026-02-01",
            "EventRecord[Id=2]",
            "StartAt",
            "2026-01-15");
        Assert.Equal(expected, message);
    }

    [Fact]
    public async Task InclusiveEnds_WithoutGap_Load()
    {
        var csv =
            """
            Level,StartExp,MaxExp
            1,0,99
            2,100,199
            """;
        using var dir = new CsvTestDirectory();
        dir.Write(ExpFile, csv);
        var staticData = new ExpStaticData(NullLogger.Instance);

        await staticData.LoadAsync(dir.Path);

        Assert.Equal(2, staticData.Current.Exp.Records.Length);
    }

    [Theory]
    [InlineData("100", true)]
    [InlineData("102", false)]
    public async Task InclusiveEnds_OverlapOrGap_Fails(string nextStart, bool isOverlap)
    {
        var csv = "Level,StartExp,MaxExp\n1,0,100\n2," + nextStart + ",199";
        using var dir = new CsvTestDirectory();
        dir.Write(ExpFile, csv);
        var staticData = new ExpStaticData(NullLogger.Instance);

        var exception = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var format = isOverlap ? SdpMessages.Composite.IntervalOverlap : SdpMessages.Composite.IntervalGap;
        var expected = Message(format, ExpFile, "ExpRecord[Level=1]", "MaxExp", "100", "ExpRecord[Level=2]", "StartExp", nextStart);
        Assert.Equal(expected, Assert.Single(exception.InnerExceptions).Message);
    }

    [Fact]
    public async Task ExclusiveEnds_WithGap_FailsAndNamesKeylessRecord()
    {
        var csv =
            """
            From,To,Grade
            0,60,F
            70,80,C
            """;
        using var dir = new CsvTestDirectory();
        dir.Write(ScoreFile, csv);
        var staticData = new ScoreStaticData(NullLogger.Instance);

        var exception = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var expected = Message(SdpMessages.Composite.IntervalGap, ScoreFile, "ScoreRecord", "To", "60", "ScoreRecord", "From", "70");
        Assert.Equal(expected, Assert.Single(exception.InnerExceptions).Message);
    }

    private static async Task<EventStaticData> LoadEvents(string csv)
    {
        using var dir = new CsvTestDirectory();
        dir.Write(EventsFile, csv);
        var staticData = new EventStaticData(NullLogger.Instance);

        await staticData.LoadAsync(dir.Path);

        return staticData;
    }

    private static async Task<string> LoadEventsFailure(string csv)
    {
        using var dir = new CsvTestDirectory();
        dir.Write(EventsFile, csv);
        var staticData = new EventStaticData(NullLogger.Instance);

        var exception = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        return Assert.Single(exception.InnerExceptions).Message;
    }

    // 첫 인자는 "Events.Sheet1.csv" 같은 CSV 파일 이름이다. 문구는 그 이름을 이루는 Excel 파일과 시트로 시작한다.
    private static string Message(System.Text.CompositeFormat format, params object[] arguments)
    {
        var fileNameParts = ((string)arguments[0]).Split('.');
        arguments[0] = string.Format(CultureInfo.CurrentCulture, SdpMessages.Composite.SourceLabel, fileNameParts[0], fileNameParts[1]);

        return string.Format(CultureInfo.CurrentCulture, format, arguments);
    }
}
