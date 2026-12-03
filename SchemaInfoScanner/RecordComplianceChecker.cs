using System.Globalization;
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
        var visited = new HashSet<RecordName>();

        if (recordSchemaCatalog.StaticDataRecordSchemata.Count is 0)
        {
            throw new InvalidOperationException(Messages.NoStaticDataRecordFound);
        }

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

            CheckKeyAttributeCount(recordSchema, logger);
            CheckColumnRelationDeclarations(recordSchema, logger);
            WarnColumnComparisons(recordSchema, logger);

            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                try
                {
                    SupportedTypeChecker.Check(parameterSchema, recordSchemaCatalog, visited, logger);
                }
                catch (Exception e)
                {
                    LogParameterFailure(logger, parameterSchema, e);
                    throw;
                }
            }
        }
    }

    public static int TryCheck(RecordSchemaCatalog recordSchemaCatalog, ILogger logger)
    {
        var exceptionCount = 0;
        var visited = new HashSet<RecordName>();
        foreach (var recordSchema in recordSchemaCatalog.StaticDataRecordSchemata)
        {
            if (!recordSchema.HasAttribute<StaticDataRecordAttribute>())
            {
                continue;
            }

            if (!visited.Add(recordSchema.RecordName))
            {
                var msg = string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.AlreadyVisited,
                    recordSchema.RecordName.FullName);
                LogTrace(logger, msg, null);
                continue;
            }

            try
            {
                CheckKeyAttributeCount(recordSchema, logger);
            }
            catch (InvalidAttributeUsageException)
            {
                exceptionCount += 1;
            }

            try
            {
                CheckColumnRelationDeclarations(recordSchema, logger);
            }
            catch (InvalidAttributeUsageException e)
            {
                exceptionCount += e.Violations.Count;
            }

            WarnColumnComparisons(recordSchema, logger);

            foreach (var recordParameter in recordSchema.ParameterSchemata)
            {
                try
                {
                    SupportedTypeChecker.Check(recordParameter, recordSchemaCatalog, visited, logger);
                }
                catch (Exception e)
                {
                    exceptionCount += LogParameterFailure(logger, recordParameter, e);
                }
            }
        }

        return exceptionCount;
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
    private static int LogParameterFailure(ILogger logger, ParameterSchemaBase parameterSchema, Exception exception)
    {
        if (exception is InvalidAttributeUsageException invalidUsage)
        {
            foreach (var violation in invalidUsage.Violations)
            {
                LogException(logger, violation, null);
            }

            return invalidUsage.Violations.Count;
        }

        if (exception is NotSupportedException)
        {
            LogException(logger, exception.Message, null);

            return 1;
        }

        LogException(logger, $"{parameterSchema.ParameterName.FullName}: {exception.Message}", exception);

        return 1;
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
