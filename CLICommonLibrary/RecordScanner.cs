using System.Globalization;
using CLICommonLibrary.Resources;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Collectors;

namespace CLICommonLibrary;

public static class RecordScanner
{
    public static MetadataCatalogs Scan(string csPath, ILogger logger)
    {
        var loadResults = RecordSchemaLoader.Load(csPath, logger);
        var recordSchemaSet = new RecordSchemaSet(loadResults, logger);

        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        EnsureHasStaticDataRecord(recordSchemaCatalog, csPath);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);

        var exceptionCount = RecordComplianceChecker.TryCheck(recordSchemaCatalog, logger);
        if (exceptionCount > 0)
        {
            var msg = string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ExceptionCount,
                exceptionCount);
            LogError(logger, msg, null);
        }

        return new(recordSchemaCatalog);
    }

    public static async Task<MetadataCatalogs> ScanAsync(string csPath, ILogger logger, CancellationToken cancellationToken = default)
    {
        var loadResults = await RecordSchemaLoader.LoadAsync(csPath, logger, cancellationToken);
        var recordSchemaSet = new RecordSchemaSet(loadResults, logger);

        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        EnsureHasStaticDataRecord(recordSchemaCatalog, csPath);
        RecordComplianceChecker.Check(recordSchemaCatalog, logger);

        var exceptionCount = RecordComplianceChecker.TryCheck(recordSchemaCatalog, logger);
        if (exceptionCount > 0)
        {
            var msg = string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ExceptionCount,
                exceptionCount);
            LogError(logger, msg, null);
        }

        return new(recordSchemaCatalog);
    }

    private static void EnsureHasStaticDataRecord(RecordSchemaCatalog recordSchemaCatalog, string csPath)
    {
        if (recordSchemaCatalog.StaticDataRecordSchemata.Count > 0)
        {
            return;
        }

        throw new CliInputException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.NoStaticDataRecordInPath,
            Path.GetFullPath(csPath)));
    }

    private static readonly Action<ILogger, string, Exception?> LogError =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(0, nameof(LogError)), "{Message}");
}
