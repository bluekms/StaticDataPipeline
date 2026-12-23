using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using Sdp.Csv;
using Sdp.Resources;

namespace Sdp.Manager;

public static class TableSetLoaderHelper
{
    private const string CsvErrorMark = "Sdp.CsvError";

    public static async Task<T> LoadTableAsync<T>(
        Func<string, Task<string>> readCsvAsync,
        string tableName,
        Func<Func<string, Task<string>>, ILogger, Task<T>> loadAsync,
        ILogger logger)
    {
        var stopwatch = Stopwatch.StartNew();

        var table = await loadAsync(readCsvAsync, logger).ConfigureAwait(false);

        stopwatch.Stop();
        logger.LogTrace(Messages.LoadedTable, tableName, stopwatch.ElapsedMilliseconds);

        return table;
    }

    // 오류마다 로거를 부르지 않는다. 유니티의 Debug.LogError 는 부를 때마다 스택 트레이스를 뜬다.
    internal static void LogLoadFailure(ILogger logger, Exception error, long elapsedMs)
    {
        var errors = new ReadOnlyCollection<Exception>([error]);
        if (error is AggregateException aggregate && aggregate.InnerExceptions.Count > 0)
        {
            errors = aggregate.Flatten().InnerExceptions;
        }

        var canceled = errors.All(inner => inner is OperationCanceledException);
        if (canceled)
        {
            logger.LogWarning(Messages.LoadAsyncCanceled, elapsedMs);
            return;
        }

        if (!logger.IsEnabled(LogLevel.Error))
        {
            return;
        }

        var sb = new StringBuilder();
        foreach (var inner in errors)
        {
            sb.AppendLine().Append(inner.Message);
        }

        logger.LogError(Messages.LoadAsyncFailed, elapsedMs, errors.Count, sb.ToString());
    }

    public static string TablesFailedToLoadMessage
        => Messages.TablesFailedToLoad;

    public static string ForeignKeyValidationFailedMessage
        => Messages.FkValidationFailed;

    public static Exception FkValueNotFoundError(CsvSource? source, string record, string parameterName, string value, string target)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.FkValueNotFound,
            record,
            parameterName,
            value,
            target,
            CsvSource.LabelOf(source)));
    }

    public static Exception SwitchFkValueNotFoundError(
        CsvSource? source,
        string record,
        string parameterName,
        string value,
        string target,
        string conditionColumn,
        string conditionValue)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.SwitchFkValueNotFound,
            record,
            parameterName,
            value,
            target,
            conditionColumn,
            conditionValue,
            CsvSource.LabelOf(source)));
    }

    public static Exception IntervalStartAfterEndError(
        CsvSource? source,
        string row,
        string startColumn,
        string start,
        string endColumn,
        string? end)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.IntervalStartAfterEnd,
            CsvSource.LabelOf(source),
            row,
            startColumn,
            start,
            endColumn,
            end));
    }

    // 끝이 null 인 구간은 끝없이 이어지므로 그 뒤에 시작하는 구간과 겹친다. 끝에 적을 값이 없어 문구를 따로 둔다.
    public static Exception IntervalOverlapError(
        CsvSource? source,
        string previousRow,
        string endColumn,
        string? previousEnd,
        string nextRow,
        string startColumn,
        string nextStart)
    {
        if (previousEnd is null)
        {
            return new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.IntervalOverlapAfterOpenEnd,
                CsvSource.LabelOf(source),
                previousRow,
                endColumn,
                nextRow,
                startColumn,
                nextStart));
        }

        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.IntervalOverlap,
            CsvSource.LabelOf(source),
            previousRow,
            endColumn,
            previousEnd,
            nextRow,
            startColumn,
            nextStart));
    }

    public static Exception IntervalGapError(
        CsvSource? source,
        string previousRow,
        string endColumn,
        string? previousEnd,
        string nextRow,
        string startColumn,
        string nextStart)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.IntervalGap,
            CsvSource.LabelOf(source),
            previousRow,
            endColumn,
            previousEnd,
            nextRow,
            startColumn,
            nextStart));
    }

    public static Exception DuplicateKeyError(CsvSource? source, string[] keyColumns, string[] keyValues)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.CsvDuplicateKey,
            CsvSource.LabelOf(source),
            CsvMapperHelper.Quoted(keyValues),
            CsvMapperHelper.Quoted(keyColumns)));
    }

    public static Exception SwitchFkConditionNotMatchedError(
        CsvSource? source,
        string record,
        string parameterName,
        string conditionColumn,
        string conditionValue)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.SwitchFkConditionValueNotMatched,
            record,
            parameterName,
            conditionColumn,
            conditionValue,
            CsvSource.LabelOf(source)));
    }

    public static void AddErrorsNotReportedBy(
        List<Exception> errors,
        IReadOnlyCollection<Exception> candidates,
        params Task[] sameCsvReaders)
    {
        var reported = new HashSet<string>(StringComparer.Ordinal);
        foreach (var sameCsvReader in sameCsvReaders)
        {
            if (sameCsvReader.Exception is null)
            {
                continue;
            }

            foreach (var error in sameCsvReader.Exception.InnerExceptions.Where(IsCsvError))
            {
                reported.Add(ErrorIdentity(error));
            }
        }

        foreach (var candidate in candidates)
        {
            if (IsCsvError(candidate) && reported.Contains(ErrorIdentity(candidate)))
            {
                continue;
            }

            errors.Add(candidate);
        }
    }

    public static void MarkAsCsvError(Exception error)
    {
        error.Data[CsvErrorMark] = true;
    }

    private static bool IsCsvError(Exception error)
    {
        return error.Data.Contains(CsvErrorMark);
    }

    private static string ErrorIdentity(Exception error)
    {
        return error.GetType().FullName + ": " + error.Message;
    }
}
