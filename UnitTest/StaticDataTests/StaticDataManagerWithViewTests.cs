using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using Sdp.View;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.StaticDataTests;

public partial class StaticDataManagerWithViewTests(ITestOutputHelper testOutputHelper)
{
    [StaticDataRecord("Catalog", "Events")]
    private sealed partial record EventRecord([Key] int Id, string Name);

    [StaticDataRecord("Catalog", "Weapons")]
    private sealed partial record WeaponRecord(
        [Key] int Id,
        [ForeignKey("Events", "Id")] int EventId,
        string Name,
        int AttackPower);

    [StaticDataRecord("Catalog", "Armors")]
    private sealed partial record ArmorRecord(
        [Key] int Id,
        [ForeignKey("Events", "Id")] int EventId,
        string Name,
        int DefensePower);

    private enum EquipmentType
    {
        Weapon,
        Armor,
    }

    private sealed partial record Equipment(
        int Id,
        EquipmentType Type,
        string Name,
        int AttackPower,
        int DefensePower);

    private partial class EventTable(ImmutableArray<EventRecord> records)
        : StaticDataTable<EventRecord>(records);

    private partial class WeaponTable(ImmutableArray<WeaponRecord> records)
        : StaticDataTable<WeaponRecord>(records);

    private partial class ArmorTable(ImmutableArray<ArmorRecord> records)
        : StaticDataTable<ArmorRecord>(records);

    private sealed partial record EventBundle(
        EventRecord Event,
        IReadOnlyList<Equipment> Equipment);

    private partial class EventBundleView(GameStaticData.TableSet tables)
        : StaticDataView<GameStaticData.TableSet>(tables)
    {
        private readonly UniqueIndex<int, EventBundle> byEventId = Build(tables);

        public EventBundle Get(int eventId)
            => byEventId.Get(eventId);

        private static UniqueIndex<int, EventBundle> Build(GameStaticData.TableSet t)
        {
            var weaponsByEvent = new MultiIndex<int, WeaponRecord>(t.Weapons.Records, x => x.EventId);
            var armorsByEvent = new MultiIndex<int, ArmorRecord>(t.Armors.Records, x => x.EventId);

            var bundles = new List<EventBundle>();
            foreach (var ev in t.Events.Records)
            {
                var equipment = new List<Equipment>();

                foreach (var weapon in weaponsByEvent.Get(ev.Id))
                {
                    equipment.Add(new Equipment(
                        weapon.Id,
                        EquipmentType.Weapon,
                        weapon.Name,
                        weapon.AttackPower,
                        0));
                }

                foreach (var armor in armorsByEvent.Get(ev.Id))
                {
                    equipment.Add(new Equipment(
                        armor.Id,
                        EquipmentType.Armor,
                        armor.Name,
                        0,
                        armor.DefensePower));
                }

                bundles.Add(new EventBundle(ev, equipment));
            }

            return new UniqueIndex<int, EventBundle>(bundles, b => b.Event.Id);
        }
    }

    private sealed partial record EventAttackTotal(int EventId, int TotalAttackPower);

    private partial class EventAttackTotalView(GameStaticData.TableSet tables)
        : StaticDataView<GameStaticData.TableSet>(tables)
    {
        private readonly UniqueIndex<int, EventAttackTotal> byEventId = Build(tables);

        public EventAttackTotal Get(int eventId)
            => byEventId.Get(eventId);

        private static UniqueIndex<int, EventAttackTotal> Build(GameStaticData.TableSet t)
        {
            var weaponsByEvent = new MultiIndex<int, WeaponRecord>(t.Weapons.Records, w => w.EventId);

            var totals = new List<EventAttackTotal>();
            foreach (var ev in t.Events.Records)
            {
                var total = 0;
                foreach (var weapon in weaponsByEvent.Get(ev.Id))
                {
                    total += weapon.AttackPower;
                }

                totals.Add(new EventAttackTotal(ev.Id, total));
            }

            return new UniqueIndex<int, EventAttackTotal>(totals, x => x.EventId);
        }
    }

    private partial class GameStaticData(ILogger logger)
        : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
    {
        public sealed partial record TableSet(
            EventTable Events,
            WeaponTable Weapons,
            ArmorTable Armors);

        public sealed partial record ViewSet(
            EventBundleView EventBundles,
            EventAttackTotalView EventAttackTotals);
    }

    private partial class LoggerlessGameStaticData
        : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>;

    private partial class BlockingGameStaticData(
        ILogger logger,
        ManualResetEventSlim started,
        ManualResetEventSlim gate)
        : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
    {
        protected override void Validate(GameStaticData.TableSet tableSet)
        {
            started.Set();
            gate.Wait(TimeSpan.FromSeconds(10));
        }
    }

    private static bool IsViewFailure(Exception error, string viewTypeName, string causeMessage)
    {
        return error.Message.Contains(viewTypeName, StringComparison.Ordinal)
            && error.InnerException?.Message == causeMessage;
    }

    private partial class FailingViewA : StaticDataView<FailingViewManager.TableSet>
    {
        public FailingViewA(FailingViewManager.TableSet tables)
            : base(tables)
        {
            throw new InvalidOperationException("failure A");
        }
    }

    private partial class FailingViewB : StaticDataView<FailingViewManager.TableSet>
    {
        public FailingViewB(FailingViewManager.TableSet tables)
            : base(tables)
        {
            throw new InvalidOperationException("failure B");
        }
    }

    private partial class FailingViewManager(ILogger logger)
        : StaticDataManager<FailingViewManager.TableSet, FailingViewManager.ViewSet>(logger)
    {
        public sealed partial record TableSet(
            EventTable Events,
            WeaponTable Weapons,
            ArmorTable Armors);

        public sealed partial record ViewSet(
            FailingViewA A,
            FailingViewB B);
    }

    private partial class ValidateThrowingViewA(ValidateThrowingViewManager.TableSet tables)
        : StaticDataView<ValidateThrowingViewManager.TableSet>(tables)
    {
        protected override void Validate()
        {
            throw new InvalidOperationException("validate failure A");
        }
    }

    private partial class ValidateThrowingViewB(ValidateThrowingViewManager.TableSet tables)
        : StaticDataView<ValidateThrowingViewManager.TableSet>(tables)
    {
        protected override void Validate()
        {
            throw new InvalidOperationException("validate failure B");
        }
    }

    private partial class ValidateThrowingViewManager(ILogger logger)
        : StaticDataManager<ValidateThrowingViewManager.TableSet, ValidateThrowingViewManager.ViewSet>(logger)
    {
        public sealed partial record TableSet(
            EventTable Events,
            WeaponTable Weapons,
            ArmorTable Armors);

        public sealed partial record ViewSet(
            ValidateThrowingViewA A,
            ValidateThrowingViewB B);
    }

    private partial class WeaponReadingView(WeaponReadingViewManager.TableSet tables)
        : StaticDataView<WeaponReadingViewManager.TableSet>(tables)
    {
        protected override void Validate()
        {
            if (Tables.Weapons.Records.All(weapon => weapon.AttackPower < 100) || Tables.Armors.Records.Length == 0)
            {
                throw new InvalidOperationException("공격력 100 이상인 무기가 없습니다");
            }
        }
    }

    private partial class WeaponReadingViewManager(ILogger logger)
        : StaticDataManager<WeaponReadingViewManager.TableSet, WeaponReadingViewManager.ViewSet>(logger)
    {
        public sealed partial record TableSet(
            EventTable Events,
            WeaponTable Weapons,
            ArmorTable Armors);

        public sealed partial record ViewSet(WeaponReadingView WeaponReading);
    }

    [Fact]
    public async Task LoadAsync_BuildsViewFromTables()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<StaticDataManagerWithViewTests>() is not TestOutputLogger<StaticDataManagerWithViewTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dir = new CsvTestDirectory();
        WriteSampleCsvs(dir);

        var manager = new GameStaticData(logger);
        await manager.LoadAsync(dir.Path);

        var currentStaticData = manager.Current;

        var bundle = currentStaticData.Views.EventBundles.Get(1);
        Assert.Equal("WinterFest", bundle.Event.Name);
        Assert.Equal(3, bundle.Equipment.Count);
        Assert.Equal(2, bundle.Equipment.Count(e => e.Type == EquipmentType.Weapon));
        Assert.Single(bundle.Equipment, e => e.Type == EquipmentType.Armor);

        var bundle2 = currentStaticData.Views.EventBundles.Get(2);
        var only = Assert.Single(bundle2.Equipment);
        Assert.Equal(EquipmentType.Weapon, only.Type);

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public async Task LoadAsync_WithoutLogger_BuildsViewFromTables()
    {
        using var dir = new CsvTestDirectory();
        WriteSampleCsvs(dir);

        var manager = new LoggerlessGameStaticData();
        await manager.LoadAsync(dir.Path);

        var bundle = manager.Current.Views.EventBundles.Get(1);
        Assert.Equal("WinterFest", bundle.Event.Name);
    }

    [Fact]
    public async Task LoadAsync_BuildsMultipleViewsInOneSet()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<StaticDataManagerWithViewTests>() is not TestOutputLogger<StaticDataManagerWithViewTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dir = new CsvTestDirectory();
        WriteSampleCsvs(dir);

        var manager = new GameStaticData(logger);
        await manager.LoadAsync(dir.Path);

        var currentStaticData = manager.Current;

        Assert.Equal("WinterFest", currentStaticData.Views.EventBundles.Get(1).Event.Name);

        var total1 = currentStaticData.Views.EventAttackTotals.Get(1);
        Assert.Equal(55, total1.TotalAttackPower);

        var total2 = currentStaticData.Views.EventAttackTotals.Get(2);
        Assert.Equal(40, total2.TotalAttackPower);

        Assert.Throws<KeyNotFoundException>(() => currentStaticData.Views.EventAttackTotals.Get(99));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public async Task LoadAsync_AggregatesViewBuildFailures()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<StaticDataManagerWithViewTests>() is not TestOutputLogger<StaticDataManagerWithViewTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dir = new CsvTestDirectory();
        WriteSampleCsvs(dir);

        var manager = new FailingViewManager(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(
            () => manager.LoadAsync(dir.Path));
        Assert.Equal(2, ex.InnerExceptions.Count);
        Assert.Contains(ex.InnerExceptions, e => IsViewFailure(e, "FailingViewA", "failure A"));
        Assert.Contains(ex.InnerExceptions, e => IsViewFailure(e, "FailingViewB", "failure B"));
        var log = Assert.Single(logger.Logs);
        Assert.Equal(LogLevel.Error, log.LogLevel);
        var lines = log.Message.Split(Environment.NewLine);
        Assert.Equal(3, lines.Length);
        Assert.Contains("failure A", lines[1], StringComparison.Ordinal);
        Assert.Contains("failure B", lines[2], StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadAsync_AggregatesViewValidateFailures()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<StaticDataManagerWithViewTests>() is not TestOutputLogger<StaticDataManagerWithViewTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dir = new CsvTestDirectory();
        WriteSampleCsvs(dir);

        var manager = new ValidateThrowingViewManager(logger);

        var ex = await Assert.ThrowsAsync<AggregateException>(
            () => manager.LoadAsync(dir.Path));
        Assert.Equal(2, ex.InnerExceptions.Count);
        Assert.Contains(ex.InnerExceptions, e => IsViewFailure(e, "ValidateThrowingViewA", "validate failure A"));
        Assert.Contains(ex.InnerExceptions, e => IsViewFailure(e, "ValidateThrowingViewB", "validate failure B"));
        Assert.Single(logger.Logs);
    }

    [Theory]
    [InlineData("en", "One or more views failed to build. (WeaponReadingView { Error = 공격력 100 이상인 무기가 없습니다, Sheets = [Catalog.Weapons, Catalog.Armors] })")]
    [InlineData("ko", "하나 이상의 뷰 생성에 실패했습니다. (WeaponReadingView { Error = 공격력 100 이상인 무기가 없습니다, Sheets = [Catalog.Weapons, Catalog.Armors] })")]
    public async Task LoadAsync_ViewFailureNamesTheSheetsTheViewReads(string locale, string expected)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<StaticDataManagerWithViewTests>() is not TestOutputLogger<StaticDataManagerWithViewTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            using var dir = new CsvTestDirectory();
            WriteSampleCsvs(dir);

            var manager = new WeaponReadingViewManager(logger);

            var ex = await Assert.ThrowsAsync<AggregateException>(
                () => manager.LoadAsync(dir.Path));
            Assert.Equal(expected, ex.Message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }

        Assert.Single(logger.Logs);
    }

    [Theory]
    [InlineData("en", "LoadAsync is already in progress; concurrent loads are not supported.")]
    [InlineData("ko", "LoadAsync가 이미 실행 중입니다. 동시 로드는 지원하지 않습니다.")]
    public async Task LoadAsync_Reentrant_ThrowsLocalizedMessage(string locale, string expected)
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<StaticDataManagerWithViewTests>() is not TestOutputLogger<StaticDataManagerWithViewTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        var savedCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        try
        {
            using var dir = new CsvTestDirectory();
            WriteSampleCsvs(dir);

            using var started = new ManualResetEventSlim();
            using var gate = new ManualResetEventSlim();
            var manager = new BlockingGameStaticData(logger, started, gate);

            var first = Task.Run(() => manager.LoadAsync(dir.Path));
            Assert.True(started.Wait(TimeSpan.FromSeconds(5)));

            // 단언이 실패해도 gate 해제와 첫 로드 수습을 보장한다. 그렇지 않으면 using 해제로
            // dispose 된 gate 를 배경 태스크가 계속 대기하고 first 가 unobserved 로 남는다.
            try
            {
                var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                    () => manager.LoadAsync(dir.Path));
                Assert.Equal(expected, ex.Message);
            }
            finally
            {
                gate.Set();
                await first;
            }

            Assert.Empty(logger.Logs);
        }
        finally
        {
            CultureInfo.CurrentUICulture = savedCulture;
        }
    }

    [Fact]
    public async Task ConcurrentLoadAndRead_AlwaysSeesCompleteView()
    {
        var factory = new TestOutputLoggerFactory(testOutputHelper, LogLevel.Warning);
        if (factory.CreateLogger<StaticDataManagerWithViewTests>() is not TestOutputLogger<StaticDataManagerWithViewTests> logger)
        {
            throw new InvalidOperationException("Logger creation failed.");
        }

        using var dirA = new CsvTestDirectory();
        using var dirB = new CsvTestDirectory();
        WriteSampleCsvs(dirA);
        WriteSampleCsvs(dirB, eventNameSuffix: "_B");

        var manager = new GameStaticData(logger);
        await manager.LoadAsync(dirA.Path);

        // 단언 실패로 Cancel/Join 없이 unwind 되어 cts 가 dispose 되어도 배경 스레드가
        // ObjectDisposedException 으로 죽지 않도록, dispose 와 무관한 토큰을 미리 캡처한다.
        using var cts = new CancellationTokenSource();
        var token = cts.Token;

        var loaderThread = new Thread(() =>
        {
            var toggle = false;
            while (!token.IsCancellationRequested)
            {
                manager.LoadAsync(toggle ? dirB.Path : dirA.Path).GetAwaiter().GetResult();
                toggle = !toggle;
            }
        });
        loaderThread.IsBackground = true;
        loaderThread.Start();

        for (var i = 0; i < 5000; i++)
        {
            var currentStaticData = manager.Current;
            var name = currentStaticData.Views.EventBundles.Get(1).Event.Name;
            Assert.True(
                name == "WinterFest" || name == "WinterFest_B",
                FormattableString.Invariant($"Unexpected: {name}"));
        }

        cts.Cancel();
        loaderThread.Join();

        Assert.Empty(logger.Logs);
    }

    private static void WriteSampleCsvs(CsvTestDirectory dir, string eventNameSuffix = "")
    {
        var events = new StringBuilder();
        events.AppendLine("Id,Name");
        events.AppendLine(FormattableString.Invariant($"1,WinterFest{eventNameSuffix}"));
        events.AppendLine(FormattableString.Invariant($"2,SummerFest{eventNameSuffix}"));

        var weapons = new StringBuilder();
        weapons.AppendLine("Id,EventId,Name,AttackPower");
        weapons.AppendLine("1,1,IceSword,30");
        weapons.AppendLine("2,1,FrostBow,25");
        weapons.AppendLine("3,2,SunBlade,40");

        var armors = new StringBuilder();
        armors.AppendLine("Id,EventId,Name,DefensePower");
        armors.AppendLine("1,1,WinterCoat,15");

        dir.Write("Catalog.Events.csv", events.ToString());
        dir.Write("Catalog.Weapons.csv", weapons.ToString());
        dir.Write("Catalog.Armors.csv", armors.ToString());
    }
}
