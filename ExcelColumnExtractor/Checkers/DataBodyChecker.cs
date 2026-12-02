using ExcelColumnExtractor.Aggregator;
using ExcelColumnExtractor.Exceptions;
using ExcelColumnExtractor.Mappings;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;

namespace ExcelColumnExtractor.Checkers;

public static class DataBodyChecker
{
    public static void Check(
        MetadataCatalogs metadataCatalogs,
        ExtractedTableMap extractedTableMap,
        ILogger<Program> logger)
    {
        var failures = new List<ExtractionException.Failure>();

        foreach (var (recordSchema, table) in extractedTableMap.SortedTables)
        {
            try
            {
                CheckTable(metadataCatalogs, recordSchema, table);
            }
            catch (Exception e)
            {
                failures.Add(new(recordSchema, e));
                var exceptionForLog = InputFailure.ExceptionForLog(e);
                LogError(logger, recordSchema, e.Message, exceptionForLog);
            }
        }

        if (failures.Count > 0)
        {
            throw new ExtractionException(failures);
        }
    }

    private static void CheckTable(
        MetadataCatalogs metadataCatalogs,
        RecordSchema recordSchema,
        BodyColumnAggregator.ExtractedTable table)
    {
        var intervalRows = IntervalChecker.CreateRows(recordSchema);

        foreach (var row in table.Rows)
        {
            var context = CompatibilityContext.CreateNoCollect(metadataCatalogs, row.Data);

            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                parameterSchema.CheckCompatibility(context);
            }

            ColumnComparisonChecker.Check(recordSchema.ParameterSchemata, context);
            intervalRows?.Add(context);
        }

        intervalRows?.Check();
    }

    private static readonly Action<ILogger, RecordSchema, string, Exception?> LogError =
        LoggerMessage.Define<RecordSchema, string>(LogLevel.Error, new EventId(0, nameof(DataBodyChecker)), "{RecordSchema}: {ErrorMessage}");
}
