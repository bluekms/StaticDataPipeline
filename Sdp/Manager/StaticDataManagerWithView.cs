using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sdp.Resources;

namespace Sdp.Manager;

public abstract class StaticDataManager<TTableSet, TViewSet>(ILogger logger)
    where TTableSet : class
    where TViewSet : class
{
    private volatile TableAndViewSet current = null!;
    private int loading;

    protected StaticDataManager()
        : this(NullLogger.Instance)
    {
    }

    public TableAndViewSet Current => current;

    public Task LoadAsync(string csvDir)
    {
        return LoadAsync(fileName => File.ReadAllTextAsync(Path.Combine(csvDir, fileName)));
    }

    // readCsvAsync 는 CSV 파일 이름을 받아 그 내용을 돌려준다. 유니티 안드로이드의 StreamingAssets 처럼 File 로 읽을 수 없는 곳을 위한 것이다.
    // 파일마다 한 번씩, 모두 이 메서드를 부른 스레드에서 호출된다.
    public async Task LoadAsync(Func<string, Task<string>> readCsvAsync)
    {
        if (Interlocked.CompareExchange(ref loading, 1, 0) != 0)
        {
            throw new InvalidOperationException(Messages.LoadAsyncAlreadyInProgress);
        }

        var stopwatch = Stopwatch.StartNew();

        try
        {
            var csvReads = new CsvReadCache(readCsvAsync);
            var loadingTableSet = LoadTableSetAsync(csvReads.ReadAsync, logger);

            // 읽기는 모두 위 호출이 돌아오기 전에 시작됐다. 테이블이 다 로드될 때까지 CSV 내용을 붙잡지 않도록 비운다.
            csvReads.Clear();

            var tableSet = await loadingTableSet.ConfigureAwait(false);
            ValidateForeignKeys(tableSet);
            Validate(tableSet);

            var viewSet = BuildViewSet(tableSet, logger);
            current = new TableAndViewSet(tableSet, viewSet);

            stopwatch.Stop();
            logger.LogInformation(
                Messages.LoadAsyncCompleted,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception error)
        {
            TableSetLoaderHelper.LogLoadFailure(logger, error, stopwatch.ElapsedMilliseconds);
            throw;
        }
        finally
        {
            Interlocked.Exchange(ref loading, 0);
        }
    }

    protected abstract Task<TTableSet> LoadTableSetAsync(Func<string, Task<string>> readCsvAsync, ILogger logger);

    protected abstract void ValidateForeignKeys(TTableSet tableSet);

    protected abstract TViewSet BuildViewSet(TTableSet tableSet, ILogger logger);

    protected virtual void Validate(TTableSet tableSet)
    {
    }

    public sealed record TableAndViewSet(TTableSet Tables, TViewSet Views);
}
