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

    [StaticDataRecord("Events", "Sheet1")]
    [Interval(nameof(StartAt), nameof(EndAt), GroupBy = nameof(EventGroup))]
    private partial record EventRecord(
        [Key] int Id,
        int EventGroup,
        [DateTimeFormat("yyyy-MM-dd")] DateTime StartAt,
        [DateTimeFormat("yyyy-MM-dd")] [NullString("")] DateTime? EndAt,
        bool IsHidden);

    [StaticDataRecord("Exp", "Sheet1")]
    [Interval(nameof(StartExp), nameof(MaxExp), EndInclusive = true, AllowGap = false)]
    private partial record ExpRecord([Key] int Level, long StartExp, long MaxExp);

    [StaticDataRecord("Score", "Sheet1")]
    [Interval(nameof(From), nameof(To), AllowGap = false)]
    private partial record ScoreRecord(decimal From, decimal To, string Grade);

    private sealed partial class EventTable(ImmutableArray<EventRecord> records)
        : StaticDataTable<EventRecord>(records.Where(x => !x.IsHidden).ToImmutableArray());

    private sealed partial class ExpTable(ImmutableArray<ExpRecord> records)
        : StaticDataTable<ExpRecord>(records);

    private sealed partial class ScoreTable(ImmutableArray<ScoreRecord> records)
        : StaticDataTable<ScoreRecord>(records);

    private sealed partial class EventStaticData(ILogger logger)
        : StaticDataManager<EventStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(EventTable? Events);
    }

    private sealed partial class ExpStaticData(ILogger logger)
        : StaticDataManager<ExpStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(ExpTable? Exp);
    }

    private sealed partial class ScoreStaticData(ILogger logger)
        : StaticDataManager<ScoreStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(ScoreTable? Score);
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

        Assert.Equal(3, staticData.Current.Events!.Records.Length);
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
            "EndAt=2026-02-01",
            "EventRecord[Id=2]",
            "StartAt=2026-01-15");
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
            SdpMessages.Composite.IntervalOverlap,
            EventsFile,
            "EventRecord[Id=1]",
            "EndAt=",
            "EventRecord[Id=2]",
            "StartAt=2026-03-01");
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
            "StartAt=2026-02-01",
            "EndAt=2026-01-01");
        Assert.Equal(expected, message);
    }

    [Fact]
    public async Task RowsTheTableFiltersOut_AreNotChecked()
    {
        var csv =
            """
            Id,EventGroup,StartAt,EndAt,IsHidden
            1,1,2026-01-01,2026-02-01,false
            2,1,2026-01-15,2026-03-01,true
            """;

        var staticData = await LoadEvents(csv);

        Assert.Single(staticData.Current.Events!.Records);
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

        Assert.Equal(2, staticData.Current.Exp!.Records.Length);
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
        var expected = Message(format, ExpFile, "ExpRecord[Level=1]", "MaxExp=100", "ExpRecord[Level=2]", "StartExp=" + nextStart);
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

        var expected = Message(SdpMessages.Composite.IntervalGap, ScoreFile, "ScoreRecord", "To=60", "ScoreRecord", "From=70");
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

    private static string Message(System.Text.CompositeFormat format, params object[] arguments)
    {
        return string.Format(CultureInfo.CurrentCulture, format, arguments);
    }
}
