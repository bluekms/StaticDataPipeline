using ExcelColumnExtractor.Aggregator;
using ExcelColumnExtractor.Exceptions;
using ExcelColumnExtractor.Mappings;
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
        List<ExtractionException.Failure> failures,
        HashSet<BodyColumnAggregator.ExtractedRow>? rowsWithUnreadableKey = null)
    {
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
            }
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
            var context = CompatibilityContext.CreateNoCollect(metadataCatalogs, row.Data, errors: errors);
            var isRowReadable = true;

            foreach (var parameterSchema in recordSchema.ParameterSchemata)
            {
                var errorCount = errors.Count;
                parameterSchema.CheckCompatibilityOrCollect(context);
                if (errors.Count == errorCount)
                {
                    continue;
                }

                isRowReadable = false;
                if (parameterSchema.HasAttribute<KeyAttribute>())
                {
                    rowsWithUnreadableKey?.Add(row);
                }
            }

            // 읽지 못한 셀이 있는 행은 두 컬럼 비교와 구간 검사에 넣지 않는다.
            if (!isRowReadable)
            {
                hasUnreadableRow = true;
                continue;
            }

            ColumnComparisonChecker.Check(recordSchema.ParameterSchemata, context);

            intervalRows?.Add(context);
        }

        // 행이 빠진 채로 구간을 견주면 빠진 행의 자리를 구간 사이의 틈으로 알리게 된다.
        if (!hasUnreadableRow)
        {
            intervalRows?.Check(errors);
        }
    }
}
