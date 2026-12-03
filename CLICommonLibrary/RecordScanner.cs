using System.Data;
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
        try
        {
            var loadResults = RecordSchemaLoader.Load(csPath, logger);

            return Check(loadResults, csPath, logger);
        }
        catch (SyntaxErrorException e)
        {
            throw new CliInputException(e.Message, e);
        }
    }

    public static async Task<MetadataCatalogs> ScanAsync(string csPath, ILogger logger, CancellationToken cancellationToken = default)
    {
        try
        {
            var loadResults = await RecordSchemaLoader.LoadAsync(csPath, logger, cancellationToken);

            return Check(loadResults, csPath, logger);
        }
        catch (SyntaxErrorException e)
        {
            throw new CliInputException(e.Message, e);
        }
    }

    // 선언 오류는 스캐너가 위반마다 한 줄씩 남긴다. 여기서는 개수만 알리고 스택 트레이스 없이 끝낸다.
    private static MetadataCatalogs Check(
        IReadOnlyList<RecordSchemaLoader.Result> loadResults,
        string csPath,
        ILogger logger)
    {
        var recordSchemaSet = Collect(loadResults, logger);
        var recordSchemaCatalog = new RecordSchemaCatalog(recordSchemaSet);
        EnsureHasStaticDataRecord(recordSchemaCatalog, csPath);

        var errorCount = RecordComplianceChecker.TryCheck(recordSchemaCatalog, logger);
        if (errorCount > 0)
        {
            throw new CliInputException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ExceptionCount,
                errorCount));
        }

        return new(recordSchemaCatalog);
    }

    private static RecordSchemaSet Collect(IReadOnlyList<RecordSchemaLoader.Result> loadResults, ILogger logger)
    {
        try
        {
            return new RecordSchemaSet(loadResults, logger);
        }
        catch (AggregateException e)
        {
            throw new CliInputException(e.Message, e);
        }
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
}
