using ExcelColumnExtractor.Aggregator;
using ExcelColumnExtractor.Exceptions;
using ExcelColumnExtractor.Mappings;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using Sdp.Attributes;

namespace ExcelColumnExtractor.Checkers;

public static class DataBodyChecker
{
    public static void Check(
        MetadataCatalogs metadataCatalogs,
        ExtractedTableMap extractedTableMap,
        ILogger<Program> logger,
        List<ExtractionException.Failure>? deferredFailures = null,
        HashSet<BodyColumnAggregator.ExtractedRow>? rowsWithUnreadableKey = null)
    {
        var failures = deferredFailures ?? new List<ExtractionException.Failure>();

        foreach (var (recordSchema, table) in extractedTableMap.SortedTables)
        {
            var errors = new List<Exception>();
            try
            {
                CheckTable(metadataCatalogs, recordSchema, table, errors, rowsWithUnreadableKey);
            }
            catch (Exception e)
            {
                errors.Add(e);
            }

            foreach (var error in errors)
            {
                failures.Add(new(recordSchema, error));
                if (deferredFailures is null)
                {
                    var exceptionForLog = InputFailure.ExceptionForLog(error);
                    LogError(logger, RecordErrorLine.Format(recordSchema, error.Message), exceptionForLog);
                }
            }
        }

        if (deferredFailures is null && failures.Count > 0)
        {
            throw new ExtractionException(failures);
        }
    }

    private static void CheckTable(
        MetadataCatalogs metadataCatalogs,
        RecordSchema recordSchema,
        BodyColumnAggregator.ExtractedTable table,
        List<Exception> errors,
        HashSet<BodyColumnAggregator.ExtractedRow>? rowsWithUnreadableKey)
    {
        var intervalRows = IntervalChecker.CreateRows(recordSchema);
        var hasUnreadableRow = false;

        foreach (var row in table.Rows)
        {
            var context = CompatibilityContext.CreateNoCollect(metadataCatalogs, row.Data);
            var isRowReadable = true;

            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                var startPosition = context.Position;
                try
                {
                    parameterSchema.CheckCompatibility(context);
                }
                catch (Exception e)
                {
                    errors.Add(e);
                    isRowReadable = false;

                    // 다음 파라미터를 이어서 검사하도록 위치를 이 파라미터의 마지막 셀 다음으로 옮기고 경로를 최상위로 되돌린다.
                    var cellCount = CountCells(row.Data, startPosition, parameterSchema.ColumnName);
                    context.Skip(startPosition + cellCount - context.Position);
                    context.RestorePath(string.Empty);

                    if (parameterSchema.HasAttribute<KeyAttribute>())
                    {
                        rowsWithUnreadableKey?.Add(row);
                    }
                }
            }

            // 읽지 못한 셀이 있는 행은 두 컬럼 비교와 구간 검사에 넣지 않는다.
            if (!isRowReadable)
            {
                hasUnreadableRow = true;
                continue;
            }

            try
            {
                ColumnComparisonChecker.Check(recordSchema.ParameterSchemata, context);
            }
            catch (Exception e)
            {
                errors.Add(e);
            }

            intervalRows?.Add(context);
        }

        // 행이 빠진 채로 구간을 견주면 빠진 행의 자리를 구간 사이의 틈으로 알리게 된다.
        if (!hasUnreadableRow)
        {
            intervalRows?.Check();
        }
    }

    // 한 파라미터의 셀은 헤더가 컬럼 이름과 같거나 컬럼 이름 뒤에 '.' 이나 '[' 가 이어진다.
    private static int CountCells(IReadOnlyList<CellData> cells, int startPosition, string columnName)
    {
        var count = 0;
        while (startPosition + count < cells.Count)
        {
            var header = cells[startPosition + count].Header ?? string.Empty;
            var isCellOfColumn = header == columnName
                || header.StartsWith(columnName + ".", StringComparison.Ordinal)
                || header.StartsWith(columnName + "[", StringComparison.Ordinal);
            if (!isCellOfColumn)
            {
                break;
            }

            count++;
        }

        return count;
    }

    private static readonly Action<ILogger, string, Exception?> LogError =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(0, nameof(DataBodyChecker)), "{Message}");
}
