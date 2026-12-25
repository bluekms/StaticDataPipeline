using System.Globalization;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Exceptions;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner;

public static class RecordComplianceChecker
{
    public static void Check(RecordSchemaCatalog recordSchemaCatalog, ILogger logger)
    {
        if (recordSchemaCatalog.StaticDataRecordSchemata.Count is 0)
        {
            throw new InvalidOperationException(Messages.NoStaticDataRecordFound);
        }

        var firstFailure = FindFailures(recordSchemaCatalog, logger).FirstOrDefault();
        if (firstFailure is not null)
        {
            ExceptionDispatchInfo.Capture(firstFailure).Throw();
        }
    }

    public static int TryCheck(RecordSchemaCatalog recordSchemaCatalog, ILogger logger)
    {
        return FindFailures(recordSchemaCatalog, logger).Sum(CountViolations);
    }

    // 실패를 만날 때마다 하나씩 돌려준다. Check 는 첫 실패에서 열거를 멈추므로 그 뒤의 검사는 돌지 않는다.
    private static IEnumerable<Exception> FindFailures(RecordSchemaCatalog recordSchemaCatalog, ILogger logger)
    {
        var visited = new HashSet<RecordName>();
        foreach (var recordSchema in recordSchemaCatalog.StaticDataRecordSchemata)
        {
            if (!visited.Add(recordSchema.RecordName))
            {
                var msg = string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.AlreadyVisited,
                    recordSchema.RecordName.FullName);
                LogTrace(logger, msg, null);
                continue;
            }

            var keyFailure = Catch(() => CheckKeyAttributeCount(recordSchema, logger));
            if (keyFailure is not null)
            {
                yield return keyFailure;
            }

            var relationFailure = Catch(() => CheckColumnRelationDeclarations(recordSchema, logger));
            if (relationFailure is not null)
            {
                yield return relationFailure;
            }

            WarnColumnComparisons(recordSchema, logger);

            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                var parameterFailure = CheckParameter(parameterSchema, recordSchemaCatalog, visited, logger);
                if (parameterFailure is not null)
                {
                    yield return parameterFailure;
                }
            }
        }
    }

    private static InvalidAttributeUsageException? Catch(Action check)
    {
        try
        {
            check();

            return null;
        }
        catch (InvalidAttributeUsageException e)
        {
            return e;
        }
    }

    private static Exception? CheckParameter(
        ParameterSchemaBase parameterSchema,
        RecordSchemaCatalog recordSchemaCatalog,
        HashSet<RecordName> visited,
        ILogger logger)
    {
        try
        {
            SupportedTypeChecker.Check(parameterSchema, recordSchemaCatalog, visited, logger);

            return null;
        }
        catch (Exception e)
        {
            LogParameterFailure(logger, parameterSchema, e);

            return e;
        }
    }

    private static int CountViolations(Exception failure)
    {
        return failure is InvalidAttributeUsageException invalidUsage ? invalidUsage.Violations.Count : 1;
    }

    private static void CheckKeyAttributeCount(RecordSchema recordSchema, ILogger logger)
    {
        var keyCount = recordSchema.ParameterSchemata.Count(p => p.HasAttribute<KeyAttribute>());
        if (keyCount <= 1)
        {
            return;
        }

        var message = string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.StaticDataRecordMustHaveAtMostOneKey,
            recordSchema.RecordName.FullName);
        LogException(logger, message, null);
        throw new InvalidAttributeUsageException(message);
    }

    private static void CheckColumnRelationDeclarations(RecordSchema recordSchema, ILogger logger)
    {
        var defects = ColumnComparisonChecker.FindDeclarationDefects(recordSchema.ParameterSchemata);
        defects.AddRange(IntervalChecker.FindDeclarationDefects(recordSchema));
        if (defects.Count == 0)
        {
            return;
        }

        foreach (var defect in defects)
        {
            LogException(logger, defect, null);
        }

        throw new InvalidAttributeUsageException(defects);
    }

    // 선언 규칙을 어긴 것은 문구가 고칠 곳을 말하므로 위반마다 한 줄씩, 스택 트레이스 없이 남긴다.
    private static void LogParameterFailure(ILogger logger, ParameterSchemaBase parameterSchema, Exception exception)
    {
        if (exception is InvalidAttributeUsageException invalidUsage)
        {
            foreach (var violation in invalidUsage.Violations)
            {
                LogException(logger, violation, null);
            }

            return;
        }

        if (exception is NotSupportedException)
        {
            LogException(logger, exception.Message, null);

            return;
        }

        LogException(logger, $"{parameterSchema.ParameterName.FullName}: {exception.Message}", exception);
    }

    private static void WarnColumnComparisons(RecordSchema recordSchema, ILogger logger)
    {
        foreach (var warning in ColumnComparisonChecker.FindDeclarationWarnings(recordSchema.ParameterSchemata))
        {
            LogWarning(logger, warning, null);
        }
    }

    private static readonly Action<ILogger, string, Exception?> LogTrace =
        LoggerMessage.Define<string>(LogLevel.Trace, new EventId(0, nameof(LogTrace)), "{Message}");

    private static readonly Action<ILogger, string, Exception?> LogException =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(1, nameof(LogException)), "{Message}");

    private static readonly Action<ILogger, string, Exception?> LogWarning =
        LoggerMessage.Define<string>(LogLevel.Warning, new EventId(2, nameof(LogWarning)), "{Message}");
}
