using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using Sdp.View;

namespace UnitTest.StaticDataTests;

public partial class CsvReaderLoadTests
{
    private const string SchoolCsv =
        """
        Id,Name
        1,서울대학교
        """;

    private const string StudentCsv =
        """
        Id,Name
        1,김철수
        2,이영희
        """;

    [StaticDataRecord("School", "Sheet1")]
    private sealed partial record SchoolRecord(int Id, string Name);

    [StaticDataRecord("Student", "Sheet1")]
    private sealed partial record StudentRecord(int Id, string Name);

    private sealed partial class SchoolTable : StaticDataTable<SchoolRecord>;

    private sealed partial class StudentTable : StaticDataTable<StudentRecord>;

    private sealed partial class StaticData(ILogger logger)
        : StaticDataManager<StaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            SchoolTable School,
            StudentTable Student);
    }

    private sealed partial class StudentNameView(StaticDataWithView.TableSet tables)
        : StaticDataView<StaticDataWithView.TableSet>(tables)
    {
        public List<string> Names { get; } = tables.Student.Records.Select(x => x.Name).ToList();
    }

    private sealed partial class StaticDataWithView(ILogger logger)
        : StaticDataManager<StaticDataWithView.TableSet, StaticDataWithView.ViewSet>(logger)
    {
        public sealed partial record TableSet(
            SchoolTable School,
            StudentTable Student);

        public sealed partial record ViewSet(StudentNameView StudentNames);
    }

    private sealed partial class ThreadRecordingTable : StaticDataTable<SchoolRecord>
    {
        public int ValidatedThreadId { get; private set; }

        protected override void Validate()
        {
            ValidatedThreadId = Environment.CurrentManagedThreadId;
        }
    }

    private sealed partial class ThreadRecordingStaticData(ILogger logger)
        : StaticDataManager<ThreadRecordingStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(ThreadRecordingTable School);
    }

    private sealed partial class SchoolLookupTable : StaticDataTable<SchoolRecord>;

    private sealed partial class SharedCsvStaticData(ILogger logger)
        : StaticDataManager<SharedCsvStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            SchoolTable School,
            SchoolLookupTable SchoolLookup);
    }

    [Fact]
    public async Task LoadAsync_WithReader_LoadsWithoutFiles()
    {
        var requested = new List<string>();
        var staticData = new StaticData(NullLogger.Instance);

        await staticData.LoadAsync(fileName =>
        {
            requested.Add(fileName);
            return Task.FromResult(ContentOf(fileName));
        });

        Assert.Equal(["School.Sheet1.csv", "Student.Sheet1.csv"], requested);
        var school = Assert.Single(staticData.Current.School.Records);
        Assert.Equal("서울대학교", school.Name);
        Assert.Equal(2, staticData.Current.Student.Records.Length);
    }

    [Fact]
    public async Task LoadAsync_WithReader_BuildsViews()
    {
        var staticData = new StaticDataWithView(NullLogger.Instance);

        await staticData.LoadAsync(fileName => Task.FromResult(ContentOf(fileName)));

        Assert.Equal(["김철수", "이영희"], staticData.Current.Views.StudentNames.Names);
    }

    // 유니티의 UnityWebRequest 는 메인 스레드에서만 시작할 수 있다. 읽기가 끝나기를 기다리지 않고도 모든 파일의 읽기가 시작돼 있어야 한다.
    [Fact]
    public async Task LoadAsync_WithReader_StartsEveryReadOnCallingThreadBeforeReturning()
    {
        var callerThreadId = Environment.CurrentManagedThreadId;
        var readerThreadIds = new List<int>();
        var pending = new List<PendingRead>();
        var staticData = new StaticData(NullLogger.Instance);

        var loading = staticData.LoadAsync(fileName =>
        {
            readerThreadIds.Add(Environment.CurrentManagedThreadId);
            var read = new PendingRead(fileName, new TaskCompletionSource<string>());
            pending.Add(read);
            return read.Completion.Task;
        });

        Assert.False(loading.IsCompleted);
        Assert.Equal(["School.Sheet1.csv", "Student.Sheet1.csv"], pending.Select(x => x.FileName));
        Assert.All(readerThreadIds, x => Assert.Equal(callerThreadId, x));

        foreach (var read in pending)
        {
            read.Completion.SetResult(ContentOf(read.FileName));
        }

        await loading;
        Assert.Equal(2, staticData.Current.Student.Records.Length);
    }

    // 파싱과 검증을 어느 스레드에서 돌릴지는 읽기를 어디서 끝내느냐로 호출하는 쪽이 정한다.
    [Fact]
    public async Task LoadAsync_WithReader_ParsesOnThreadThatCompletedTheRead()
    {
        var callerThreadId = Environment.CurrentManagedThreadId;
        var read = new TaskCompletionSource<string>();
        var staticData = new ThreadRecordingStaticData(NullLogger.Instance);

        var loading = staticData.LoadAsync(_ => read.Task);

        var readerThread = new Thread(() => read.SetResult(SchoolCsv));
        readerThread.Start();
        await loading;

        Assert.NotEqual(callerThreadId, readerThread.ManagedThreadId);
        Assert.Equal(readerThread.ManagedThreadId, staticData.Current.School.ValidatedThreadId);
    }

    [Fact]
    public async Task LoadAsync_WithReader_TablesShareCsv_ReadsFileOnce()
    {
        var requested = new List<string>();
        var staticData = new SharedCsvStaticData(NullLogger.Instance);

        await staticData.LoadAsync(fileName =>
        {
            requested.Add(fileName);
            return Task.FromResult(ContentOf(fileName));
        });

        Assert.Equal(["School.Sheet1.csv"], requested);
        Assert.Single(staticData.Current.School.Records);
        Assert.Single(staticData.Current.SchoolLookup.Records);
    }

    [Fact]
    public async Task LoadAsync_WithReader_TablesShareCsv_ReaderFails_ReadsAndReportsOnce()
    {
        var requested = new List<string>();
        var staticData = new SharedCsvStaticData(NullLogger.Instance);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(fileName =>
        {
            requested.Add(fileName);
            throw new IOException("읽기 실패: " + fileName);
        }));

        Assert.Equal(["School.Sheet1.csv"], requested);
        var inner = Assert.Single(ex.InnerExceptions);
        Assert.IsType<IOException>(inner);
    }

    [Fact]
    public async Task LoadAsync_WithReader_ReaderFails_ReportsReaderError()
    {
        var staticData = new StaticData(NullLogger.Instance);

        var ex = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(fileName =>
        {
            if (fileName == "Student.Sheet1.csv")
            {
                throw new IOException("읽기 실패: " + fileName);
            }

            return Task.FromResult(ContentOf(fileName));
        }));

        var inner = Assert.Single(ex.InnerExceptions);
        Assert.IsType<IOException>(inner);
        Assert.Equal("읽기 실패: Student.Sheet1.csv", inner.Message);
        Assert.Null(staticData.Current);
    }

    private static string ContentOf(string fileName)
    {
        if (fileName == "School.Sheet1.csv")
        {
            return SchoolCsv;
        }

        if (fileName == "Student.Sheet1.csv")
        {
            return StudentCsv;
        }

        throw new InvalidOperationException("테스트가 준비하지 않은 CSV: " + fileName);
    }

    private sealed record PendingRead(string FileName, TaskCompletionSource<string> Completion);
}
