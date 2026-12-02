using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Sdp.Resources;

namespace Sdp.Manager;

public static class TableSetLoaderHelper
{
    private const string CsvErrorMark = "Sdp.CsvError";

    public static async Task<T> LoadTableAsync<T>(
        string csvDir,
        string tableName,
        Func<string, ILogger, Task<T>> loadAsync,
        ILogger logger)
    {
        var stopwatch = Stopwatch.StartNew();

        var table = await loadAsync(csvDir, logger).ConfigureAwait(false);

        stopwatch.Stop();
        logger.LogTrace(Messages.LoadedTable, tableName, stopwatch.ElapsedMilliseconds);

        return table;
    }

    public static string TablesFailedToLoadMessage
        => Messages.TablesFailedToLoad;

    public static string ForeignKeyValidationFailedMessage
        => Messages.FkValidationFailed;

    public static Exception FkValueNotFoundError(string source, string parameterName, string value, string target)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.FkValueNotFound,
            source,
            parameterName,
            value,
            target));
    }

    public static Exception SwitchFkValueNotFoundError(
        string source,
        string parameterName,
        string value,
        string target,
        string conditionColumn,
        string conditionValue)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.SwitchFkValueNotFound,
            source,
            parameterName,
            value,
            target,
            conditionColumn,
            conditionValue));
    }

    public static Exception IntervalStartAfterEndError(string fileName, string row, string start, string end)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.IntervalStartAfterEnd,
            fileName,
            row,
            start,
            end));
    }

    public static Exception IntervalOverlapError(string fileName, string previousRow, string previousEnd, string nextRow, string nextStart)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.IntervalOverlap,
            fileName,
            previousRow,
            previousEnd,
            nextRow,
            nextStart));
    }

    public static Exception IntervalGapError(string fileName, string previousRow, string previousEnd, string nextRow, string nextStart)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.IntervalGap,
            fileName,
            previousRow,
            previousEnd,
            nextRow,
            nextStart));
    }

    public static Exception DuplicateKeyError(string fileName, string recordName, string key)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.CsvDuplicateKey,
            fileName,
            key,
            recordName));
    }

    public static Exception SwitchFkConditionNotMatchedError(
        string source,
        string parameterName,
        string conditionColumn,
        string conditionValue)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.SwitchFkConditionValueNotMatched,
            source,
            parameterName,
            conditionColumn,
            conditionValue));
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
