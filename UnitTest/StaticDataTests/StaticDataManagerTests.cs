using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.StaticDataTests;

public partial class StaticDataManagerTests(ITestOutputHelper testOutputHelper)
{
    [StaticDataRecord("Fake", "Sheet1")]
    private sealed partial record FakeRecord(int Id);

    private partial class FakeTable : StaticDataTable<FakeRecord>;

    private partial class FakeManager(ILogger logger)
        : StaticDataManager<FakeManager.TableSet>(logger)
    {
        public sealed partial record TableSet(FakeTable Items);
    }

    private partial class LoggerlessFakeStaticData : StaticDataManager<FakeManager.TableSet>;

    private sealed class WarningOnlyLogger : ILogger
    {
        public List<LogLevel> Levels { get; } = [];

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Levels.Add(logLevel);
            }
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel == LogLevel.Warning;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }
    }

    private partial class BlockingFakeStaticData(
        ILogger logger,
        ManualResetEventSlim started,
        ManualResetEventSlim gate)
        : StaticDataManager<FakeManager.TableSet>(logger)
    {
        protected override void Validate(FakeManager.TableSet tableSet)
        {
            started.Set();
            gate.Wait(TimeSpan.FromSeconds(10));
        }
    }

    [Fact]
    public async Task ConcurrentLoadAndRead_AlwaysSeesCompleteDataset()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<StaticDataManagerTests>() is not TestOutputLogger<StaticDataManagerTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        const int CountA = 3;
        const int CountB = 7;

        using var dirA = new CsvTestDirectory();
        using var dirB = new CsvTestDirectory();
        dirA.Write("Fake.Sheet1.csv", BuildCsv(CountA));
        dirB.Write("Fake.Sheet1.csv", BuildCsv(CountB));

        var manager = new FakeManager(logger);
        await manager.LoadAsync(dirA.Path);

        var cts = new CancellationTokenSource();

        var loaderThread = new Thread(() =>
        {
            var toggle = false;
            while (!cts.Token.IsCancellationRequested)
            {
                manager.LoadAsync(toggle ? dirB.Path : dirA.Path).GetAwaiter().GetResult();
                toggle = !toggle;
            }
        });
        loaderThread.IsBackground = true;
        loaderThread.Start();

        for (var i = 0; i < 10000; i++)
        {
            var currentStaticData = manager.Current;
            var count = currentStaticData.Items?.Records.Length;
            Assert.True(
                count == CountA || count == CountB,
                FormattableString.Invariant($"예상: {CountA} 또는 {CountB}, 실제: {count}"));
        }

        cts.Cancel();
        loaderThread.Join();

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public async Task LoadAsync_WithoutLogger_LoadsTables()
    {
        using var dir = new CsvTestDirectory();
        dir.Write("Fake.Sheet1.csv", BuildCsv(3));

        var manager = new LoggerlessFakeStaticData();
        await manager.LoadAsync(dir.Path);

        Assert.Equal(3, manager.Current.Items.Records.Length);
    }

    [Theory]
    [InlineData("en", "LoadAsync is already in progress; concurrent loads are not supported.")]
    [InlineData("ko", "LoadAsync가 이미 실행 중입니다. 동시 로드는 지원하지 않습니다.")]
    public async Task LoadAsync_Reentrant_ThrowsLocalizedMessage(string locale, string expected)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<StaticDataManagerTests>() is not TestOutputLogger<StaticDataManagerTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            using var dir = new CsvTestDirectory();
            dir.Write("Fake.Sheet1.csv", BuildCsv(3));

            using var started = new ManualResetEventSlim();
            using var gate = new ManualResetEventSlim();
            var manager = new BlockingFakeStaticData(logger, started, gate);

            var first = Task.Run(() => manager.LoadAsync(dir.Path));
            Assert.True(started.Wait(TimeSpan.FromSeconds(5)));

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => manager.LoadAsync(dir.Path));
            Assert.Equal(expected, ex.Message);

            gate.Set();
            await first;
            Assert.Empty(logger.Logs);
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }
    }

    [Fact]
    public async Task LoadAsync_CanceledWhileOnlyWarningIsEnabled_LogsOneWarning()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var logger = new WarningOnlyLogger();

        var manager = new FakeManager(logger);
        await Assert.ThrowsAsync<AggregateException>(
            () => manager.LoadAsync(fileName => Task.FromCanceled<string>(cancellation.Token)));

        var level = Assert.Single(logger.Levels);
        Assert.Equal(LogLevel.Warning, level);
    }

    private static string BuildCsv(int count)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Id");
        for (var i = 1; i <= count; i++)
        {
            sb.AppendLine(FormattableString.Invariant($"{i}"));
        }

        return sb.ToString();
    }
}
