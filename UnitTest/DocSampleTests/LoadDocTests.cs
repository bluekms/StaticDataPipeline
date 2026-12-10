using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;
using Xunit.Abstractions;

namespace UnitTest.DocSampleTests;

// Docs/ko/guide-code/03-load.md 의 선언과 오류 문구를 검증한다.
// 문서의 문구가 한글이라 문구를 단언하는 테스트는 표시 언어를 ko 로 바꿔 실행한다.
public partial class LoadDocTests(ITestOutputHelper testOutputHelper)
{
    private enum ItemCategory
    {
        Consumable,
        Weapon,
        Armor,
    }

    [StaticDataRecord("GameItems", "Items")]
    private sealed partial record ItemRecord(
        [Key] int Id,
        string Name,
        [Range(0, 1_000_000)] int Price,
        ItemCategory Category);

    [StaticDataRecord("GameItems", "Heroes")]
    private sealed partial record HeroRecord(
        int Id,
        string Name,
        int Level);

    [StaticDataRecord("GameItems", "Quests")]
    private sealed partial record QuestRecord(
        int Id,
        [RegularExpression(@"^.{1,50}$")] string Title,
        [ForeignKey("ItemTable", "Id")] int RewardItemId);

    private sealed partial class ItemTable : StaticDataTable<ItemRecord>;

    private sealed partial class HeroTable : StaticDataTable<HeroRecord>;

    private sealed partial class QuestTable : StaticDataTable<QuestRecord>;

    private sealed partial class GameStaticData(ILogger<GameStaticData> logger)
        : StaticDataManager<GameStaticData.TableSet>(logger)
    {
        public sealed partial record TableSet(
            ItemTable ItemTable,
            HeroTable HeroTable,
            QuestTable QuestTable);

        protected override void Validate(TableSet tableSet)
        {
            foreach (var quest in tableSet.QuestTable.Records)
            {
                var reward = tableSet.ItemTable.Get(quest.RewardItemId);
                if (reward.Price == 0)
                {
                    throw new InvalidOperationException($"퀘스트 {quest.Id} 의 보상 아이템 {reward.Id} 는 가격이 0 입니다.");
                }
            }
        }
    }

    private const string ItemsFile = "GameItems.Items.csv";
    private const string HeroesFile = "GameItems.Heroes.csv";
    private const string QuestsFile = "GameItems.Quests.csv";

    private const string ItemsCsv =
        """
        Id,Name,Price,Category
        1,Potion,100,Consumable
        2,Sword,5000,Weapon
        3,Shield,4000,Armor
        """;

    private const string ItemsWithPriceOutOfRangeCsv =
        """
        Id,Name,Price,Category
        1,Potion,100,Consumable
        2,Sword,2000000,Weapon
        3,Shield,4000,Armor
        """;

    private const string ItemsWithNewSwordPriceCsv =
        """
        Id,Name,Price,Category
        1,Potion,100,Consumable
        2,Sword,6000,Weapon
        3,Shield,4000,Armor
        """;

    private const string ItemsWithFreePotionCsv =
        """
        Id,Name,Price,Category
        1,Potion,0,Consumable
        2,Sword,5000,Weapon
        3,Shield,4000,Armor
        """;

    private const string HeroesCsv =
        """
        Id,Name,Level
        1,Knight,10
        2,Archer,8
        """;

    private const string QuestsCsv =
        """
        Id,Title,RewardItemId
        1,First Steps,1
        2,Forge a Sword,2
        """;

    private const string QuestsWithMissingRewardCsv =
        """
        Id,Title,RewardItemId
        1,First Steps,1
        2,Forge a Sword,9
        """;

    private static readonly string[] AllFiles = [HeroesFile, ItemsFile, QuestsFile];

    [Fact]
    public async Task LoadAsync_WithDirectory_LoadsEveryTable()
    {
        using var dir = WriteValidCsv();

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);

        var tables = staticData.Current;
        var sword = tables.ItemTable.Get(2);
        var rewards = tables.QuestTable.Records
            .Select(quest => tables.ItemTable.Get(quest.RewardItemId).Name)
            .ToArray();

        Assert.Equal(5000, sword.Price);
        Assert.Equal(2, tables.HeroTable.Records.Length);
        Assert.Equal(["Potion", "Sword"], rewards);
    }

    [Fact]
    public async Task LoadAsync_WithReadDelegate_AsksEachFileOnceByName()
    {
        var files = ValidFiles();
        var requested = new List<string>();

        Task<string> ReadCsvAsync(string fileName)
        {
            requested.Add(fileName);
            return Task.FromResult(files[fileName]);
        }

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(ReadCsvAsync);

        requested.Sort(StringComparer.Ordinal);
        Assert.Equal(AllFiles, requested);
        Assert.Equal(3, staticData.Current.ItemTable.Records.Length);
    }

    [Fact]
    public void Current_BeforeFirstLoad_IsNull()
    {
        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);

        Assert.Null(staticData.Current);
    }

    [Fact]
    public async Task LoadAsync_Again_SwapsCurrentAndKeepsOldSnapshotForHolders()
    {
        using var dir = WriteValidCsv();

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);
        var before = staticData.Current;

        dir.Write(ItemsFile, ItemsWithNewSwordPriceCsv);
        await staticData.LoadAsync(dir.Path);
        var after = staticData.Current;

        Assert.NotSame(before, after);
        Assert.Equal(5000, before.ItemTable.Get(2).Price);
        Assert.Equal(6000, after.ItemTable.Get(2).Price);
    }

    [Fact]
    public async Task LoadAsync_TableFails_ThrowsAggregateAndKeepsCurrent()
    {
        using var korean = new KoreanUiCulture();
        using var dir = WriteValidCsv();

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);
        var before = staticData.Current;

        dir.Write(ItemsFile, ItemsWithPriceOutOfRangeCsv);
        var error = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        Assert.StartsWith("하나 이상의 테이블 로드에 실패했습니다.", error.Message, StringComparison.Ordinal);
        var inner = Assert.Single(error.InnerExceptions);
        Assert.Equal(
            "'GameItems' Excel 파일의 'Items' 시트 (레코드 ItemRecord, CSV 3행): 'Price' 컬럼의 '2000000' 값은 '0'에서 '1000000' 사이여야 합니다.",
            inner.Message);
        Assert.Same(before, staticData.Current);
    }

    [Fact]
    public async Task LoadAsync_TwoFilesMissing_ReportsBothTables()
    {
        using var dir = new CsvTestDirectory();
        dir.Write(ItemsFile, ItemsCsv);

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        var error = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        Assert.Equal(2, error.InnerExceptions.Count);
        Assert.All(error.InnerExceptions, inner => Assert.IsType<FileNotFoundException>(inner));
        Assert.Null(staticData.Current);
    }

    [Fact]
    public async Task LoadAsync_ForeignKeyFails_ThrowsAggregateAndKeepsCurrent()
    {
        using var korean = new KoreanUiCulture();
        using var dir = WriteValidCsv();

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);
        var before = staticData.Current;

        dir.Write(QuestsFile, QuestsWithMissingRewardCsv);
        var error = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        Assert.StartsWith("외래 키 검증에 실패했습니다.", error.Message, StringComparison.Ordinal);
        var inner = Assert.Single(error.InnerExceptions);
        Assert.Equal(
            "'GameItems' Excel 파일의 'Quests' 시트: 'QuestRecord.RewardItemId'의 '9' 값이 'ItemTable.Id'에 없습니다.",
            inner.Message);
        Assert.Same(before, staticData.Current);
    }

    [Fact]
    public async Task LoadAsync_ManagerValidateThrows_PropagatesAsIsAndKeepsCurrent()
    {
        using var dir = WriteValidCsv();

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        await staticData.LoadAsync(dir.Path);
        var before = staticData.Current;

        dir.Write(ItemsFile, ItemsWithFreePotionCsv);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => staticData.LoadAsync(dir.Path));

        Assert.Equal("퀘스트 1 의 보상 아이템 1 는 가격이 0 입니다.", error.Message);
        Assert.Same(before, staticData.Current);
    }

    [Fact]
    public async Task LoadAsync_WhileLoading_ThrowsInvalidOperation()
    {
        using var korean = new KoreanUiCulture();
        var files = ValidFiles();
        var gate = new TaskCompletionSource();

        async Task<string> ReadCsvAsync(string fileName)
        {
            await gate.Task;
            return files[fileName];
        }

        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);
        var firstLoad = staticData.LoadAsync(ReadCsvAsync);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => staticData.LoadAsync(ReadCsvAsync));
        Assert.Equal("LoadAsync가 이미 실행 중입니다. 동시 로드는 지원하지 않습니다.", error.Message);

        gate.SetResult();
        await firstLoad;

        Assert.Equal(3, staticData.Current.ItemTable.Records.Length);
    }

    [Fact]
    public async Task LoadAsync_Succeeds_LogsCompletionAndEachTable()
    {
        using var korean = new KoreanUiCulture();
        using var dir = WriteValidCsv();
        var logger = new ConcurrentLogger();

        var staticData = new GameStaticData(logger);
        await staticData.LoadAsync(dir.Path);

        var information = Assert.Single(logger.Logs, log => log.LogLevel == LogLevel.Information);
        Assert.Matches(@"^LoadAsync 완료 \(\d+ms\)$", information.Message);

        var traces = logger.Logs
            .Where(log => log.LogLevel == LogLevel.Trace)
            .Select(log => log.Message)
            .ToList();
        Assert.Equal(3, traces.Count);
        Assert.Contains(traces, message => message.StartsWith("'ItemTable' 테이블 로드 완료 (", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LoadAsync_Fails_LogsNothing()
    {
        using var dir = new CsvTestDirectory();
        var logger = new TestOutputLogger<GameStaticData>(testOutputHelper, LogLevel.Warning);

        var staticData = new GameStaticData(logger);
        await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        Assert.Empty(logger.Logs);
    }

    [Fact]
    public async Task DependencyInjection_ScopeKeepsOneSnapshot()
    {
        using var dir = WriteValidCsv();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<GameStaticData>();
        services.AddScoped<GameStaticData.TableSet>(provider => provider.GetRequiredService<GameStaticData>().Current);
        services.AddScoped<ItemTable>(provider => provider.GetRequiredService<GameStaticData.TableSet>().ItemTable);
        services.AddScoped<QuestTable>(provider => provider.GetRequiredService<GameStaticData.TableSet>().QuestTable);

        await using var provider = services.BuildServiceProvider();
        var staticData = provider.GetRequiredService<GameStaticData>();
        await staticData.LoadAsync(dir.Path);

        await using var firstScope = provider.CreateAsyncScope();
        var itemTable = firstScope.ServiceProvider.GetRequiredService<ItemTable>();

        dir.Write(ItemsFile, ItemsWithNewSwordPriceCsv);
        await staticData.LoadAsync(dir.Path);

        var tableSetInFirstScope = firstScope.ServiceProvider.GetRequiredService<GameStaticData.TableSet>();
        Assert.Same(itemTable, tableSetInFirstScope.ItemTable);
        Assert.Equal(5000, itemTable.Get(2).Price);

        await using var secondScope = provider.CreateAsyncScope();
        var newItemTable = secondScope.ServiceProvider.GetRequiredService<ItemTable>();
        Assert.Equal(6000, newItemTable.Get(2).Price);
    }

    private static Dictionary<string, string> ValidFiles()
    {
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [ItemsFile] = ItemsCsv,
            [HeroesFile] = HeroesCsv,
            [QuestsFile] = QuestsCsv,
        };
    }

    private static CsvTestDirectory WriteValidCsv()
    {
        var dir = new CsvTestDirectory();
        foreach (var file in ValidFiles())
        {
            dir.Write(file.Key, file.Value);
        }

        return dir;
    }

    // 테이블은 병렬로 로드되어 Trace 로그가 여러 스레드에서 동시에 온다.
    private sealed class ConcurrentLogger : ILogger<GameStaticData>
    {
        public ConcurrentQueue<LoggedMessage> Logs { get; } = new();

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Logs.Enqueue(new LoggedMessage(logLevel, formatter(state, exception)));
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }
    }

    private sealed record LoggedMessage(LogLevel LogLevel, string Message);

    private sealed class KoreanUiCulture : IDisposable
    {
        private readonly CultureInfo saved = CultureInfo.CurrentUICulture;

        public KoreanUiCulture()
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ko");
        }

        public void Dispose()
        {
            CultureInfo.CurrentUICulture = saved;
        }
    }
}
