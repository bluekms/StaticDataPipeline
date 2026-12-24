using ExcelColumnExtractor.Aggregator;
using ExcelColumnExtractor.Checkers;
using ExcelColumnExtractor.Exceptions;
using ExcelColumnExtractor.Mappings;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Schemata;

namespace UnitTest.Utility;

// 추출기의 단계 하나를 돌리고, 그 단계가 오류를 모았으면 던진다.
public static class ExtractionSteps
{
    public static RequiredHeaderMap CheckRequiredHeaders(
        RecordSchemaCatalog recordSchemaCatalog,
        ExcelSheetNameMap sheetNameMap,
        string? startCell,
        ILogger logger)
    {
        var failures = new List<ExtractionException.Failure>();
        var result = RequiredHeadersChecker.Check(recordSchemaCatalog, sheetNameMap, startCell, logger, failures);
        ThrowIfAny(failures);

        return result;
    }

    public static ExtractedTableMap Aggregate(
        IReadOnlyList<RecordSchema> recordSchemaList,
        ExcelSheetNameMap sheetNameMap,
        RequiredHeaderMap requiredHeaderMap,
        ILogger logger)
    {
        var failures = new List<ExtractionException.Failure>();
        var result = BodyColumnAggregator.Aggregate(recordSchemaList, sheetNameMap, requiredHeaderMap, logger, failures);
        ThrowIfAny(failures);

        return result;
    }

    public static void CheckDataBody(MetadataCatalogs metadataCatalogs, ExtractedTableMap extractedTableMap)
    {
        var failures = new List<ExtractionException.Failure>();
        DataBodyChecker.Check(metadataCatalogs, extractedTableMap, failures);
        ThrowIfAny(failures);
    }

    public static void CheckKeyDuplicates(MetadataCatalogs metadataCatalogs, ExtractedTableMap extractedTableMap)
    {
        var failures = new List<ExtractionException.Failure>();
        KeyDuplicateChecker.Check(metadataCatalogs, extractedTableMap, failures);
        ThrowIfAny(failures);
    }

    private static void ThrowIfAny(List<ExtractionException.Failure> failures)
    {
        if (failures.Count > 0)
        {
            throw new ExtractionException(failures);
        }
    }
}
