using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sdp.Attributes;
using Sdp.Manager;
using Sdp.Table;
using UnitTest.Utility;

namespace UnitTest.DocSampleTests;

// Docs/ko/guide-code/03-load.md 의 선언과 오류 문구를 검증한다.
public partial class LoadDocTests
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

    private partial class ItemTable : StaticDataTable<ItemRecord>;

    private partial class HeroTable : StaticDataTable<HeroRecord>;

    private partial class QuestTable : StaticDataTable<QuestRecord>;

    private partial class GameStaticData(ILogger<GameStaticData> logger)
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
                    throw new InvalidOperationException($"퀘스트 {quest.Id} 의 보상 아이템 {reward.Id} 는 가격이 0 이라 보상으로 쓸 수 없습니다.");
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

    private const string HeroesWithTextLevelCsv =
        """
        Id,Name,Level
        1,Knight,10
        2,Archer,high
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

        Assert.Equal("퀘스트 1 의 보상 아이템 1 는 가격이 0 이라 보상으로 쓸 수 없습니다.", error.Message);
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
        var logger = new ConcurrentTestLogger<GameStaticData>();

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
    public async Task LoadAsync_TwoTablesFail_LogsOneErrorWithEachErrorOnItsOwnLine()
    {
        using var korean = new KoreanUiCulture();
        using var dir = WriteValidCsv();
        dir.Write(ItemsFile, ItemsWithPriceOutOfRangeCsv);
        dir.Write(HeroesFile, HeroesWithTextLevelCsv);
        var logger = new ConcurrentTestLogger<GameStaticData>();

        var staticData = new GameStaticData(logger);
        var error = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(dir.Path));

        var log = Assert.Single(logger.Logs, log => log.LogLevel != LogLevel.Trace);
        Assert.Equal(LogLevel.Error, log.LogLevel);
        var lines = log.Message.Split(Environment.NewLine);
        Assert.Equal(3, lines.Length);
        Assert.Matches(@"^LoadAsync 실패 \(\d+ms, 오류 2개\)$", lines[0]);
        Assert.Equal(
            "'GameItems' Excel 파일의 'Items' 시트 (레코드 ItemRecord, CSV 3행): 'Price' 컬럼의 '2000000' 값은 '0'에서 '1000000' 사이여야 합니다.",
            lines[1]);
        Assert.Equal(
            "'GameItems' Excel 파일의 'Heroes' 시트 (레코드 HeroRecord, CSV 3행): 'Level' 컬럼의 'high' 값을 int 타입으로 읽을 수 없습니다.",
            lines[2]);
        Assert.Equal([lines[1], lines[2]], error.InnerExceptions.Select(inner => inner.Message));
    }

    [Fact]
    public async Task LoadAsync_ManagerValidateThrows_LogsTheThrownMessage()
    {
        using var korean = new KoreanUiCulture();
        using var dir = WriteValidCsv();
        dir.Write(ItemsFile, ItemsWithFreePotionCsv);
        var logger = new ConcurrentTestLogger<GameStaticData>();

        var staticData = new GameStaticData(logger);
        await Assert.ThrowsAsync<InvalidOperationException>(() => staticData.LoadAsync(dir.Path));

        var log = Assert.Single(logger.Logs, log => log.LogLevel != LogLevel.Trace);
        Assert.Equal(LogLevel.Error, log.LogLevel);
        var lines = log.Message.Split(Environment.NewLine);
        Assert.Equal(2, lines.Length);
        Assert.Matches(@"^LoadAsync 실패 \(\d+ms, 오류 1개\)$", lines[0]);
        Assert.Equal("퀘스트 1 의 보상 아이템 1 는 가격이 0 이라 보상으로 쓸 수 없습니다.", lines[1]);
    }

    [Fact]
    public async Task LoadAsync_EveryReadCanceled_LogsOneWarningWithoutErrorLines()
    {
        using var korean = new KoreanUiCulture();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var logger = new ConcurrentTestLogger<GameStaticData>();

        var staticData = new GameStaticData(logger);
        var error = await Assert.ThrowsAsync<AggregateException>(
            () => staticData.LoadAsync(fileName => Task.FromCanceled<string>(cancellation.Token)));

        Assert.Equal(3, error.InnerExceptions.Count);
        Assert.All(error.InnerExceptions, inner => Assert.IsType<TaskCanceledException>(inner));
        var log = Assert.Single(logger.Logs);
        Assert.Equal(LogLevel.Warning, log.LogLevel);
        Assert.Matches(@"^LoadAsync 취소 \(\d+ms\)$", log.Message);
    }

    [Fact]
    public async Task LoadAsync_OneReadCanceledAndOneTableFails_LogsOneErrorWithBoth()
    {
        using var korean = new KoreanUiCulture();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var files = ValidFiles();
        files[HeroesFile] = HeroesWithTextLevelCsv;
        var logger = new ConcurrentTestLogger<GameStaticData>();

        Task<string> ReadCsvAsync(string fileName)
        {
            if (fileName == ItemsFile)
            {
                return Task.FromCanceled<string>(cancellation.Token);
            }

            return Task.FromResult(files[fileName]);
        }

        var staticData = new GameStaticData(logger);
        var error = await Assert.ThrowsAsync<AggregateException>(() => staticData.LoadAsync(ReadCsvAsync));

        var log = Assert.Single(logger.Logs, log => log.LogLevel != LogLevel.Trace);
        Assert.Equal(LogLevel.Error, log.LogLevel);
        var lines = log.Message.Split(Environment.NewLine);
        Assert.Equal(3, lines.Length);
        Assert.Matches(@"^LoadAsync 실패 \(\d+ms, 오류 2개\)$", lines[0]);
        Assert.IsType<TaskCanceledException>(error.InnerExceptions[0]);
        Assert.Equal(error.InnerExceptions[0].Message, lines[1]);
        Assert.Equal(
            "'GameItems' Excel 파일의 'Heroes' 시트 (레코드 HeroRecord, CSV 3행): 'Level' 컬럼의 'high' 값을 int 타입으로 읽을 수 없습니다.",
            lines[2]);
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
        Assert.Same(tableSetInFirstScope.QuestTable, firstScope.ServiceProvider.GetRequiredService<QuestTable>());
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
}
