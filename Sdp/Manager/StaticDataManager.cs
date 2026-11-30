using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Sdp.Resources;

namespace Sdp.Manager;

public abstract class StaticDataManager<TTableSet>(ILogger logger)
    where TTableSet : class
{
    private volatile TTableSet current = null!;
    private int loading;

    public TTableSet Current => current;

    public async Task LoadAsync(string csvDir)
    {
        if (Interlocked.CompareExchange(ref loading, 1, 0) != 0)
        {
            throw new InvalidOperationException(Messages.LoadAsyncAlreadyInProgress);
        }

        try
        {
            var stopwatch = Stopwatch.StartNew();

            var tableSet = await LoadTableSetAsync(csvDir, logger).ConfigureAwait(false);
            ValidateForeignKeys(tableSet);
            Validate(tableSet);
            current = tableSet;

            stopwatch.Stop();
            logger.LogInformation(
                Messages.LoadAsyncCompleted,
                stopwatch.ElapsedMilliseconds);
        }
        finally
        {
            Interlocked.Exchange(ref loading, 0);
        }
    }

    protected abstract Task<TTableSet> LoadTableSetAsync(string csvDir, ILogger logger);

    protected abstract void ValidateForeignKeys(TTableSet tableSet);

    protected virtual void Validate(TTableSet tableSet)
    {
    }
}
