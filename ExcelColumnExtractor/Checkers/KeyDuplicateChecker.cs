using System.Globalization;
using ExcelColumnExtractor.Aggregator;
using ExcelColumnExtractor.Exceptions;
using ExcelColumnExtractor.Mappings;
using ExcelColumnExtractor.Resources;
using ExcelColumnExtractor.Scanners;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Schemata;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace ExcelColumnExtractor.Checkers;

public static class KeyDuplicateChecker
{
    public static void Check(
        MetadataCatalogs metadataCatalogs,
        ExtractedTableMap extractedTableMap,
        ILogger<Program> logger,
        List<ExtractionException.Failure>? deferredFailures = null,
        IReadOnlySet<BodyColumnAggregator.ExtractedRow>? rowsWithUnreadableKey = null)
    {
        var failures = deferredFailures ?? new List<ExtractionException.Failure>();

        foreach (var (recordSchema, table) in extractedTableMap.SortedTables)
        {
            try
            {
                CheckTable(metadataCatalogs, recordSchema, table, rowsWithUnreadableKey);
            }
            catch (Exception e)
            {
                failures.Add(new(recordSchema, e));
                if (deferredFailures is null)
                {
                    var exceptionForLog = InputFailure.ExceptionForLog(e);
                    LogError(logger, RecordErrorLine.Format(recordSchema, e.Message), exceptionForLog);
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
        IReadOnlySet<BodyColumnAggregator.ExtractedRow>? rowsWithUnreadableKey)
    {
        var keyParameter = recordSchema.ParameterSchemata
            .FirstOrDefault(p => p.HasAttribute<KeyAttribute>());

        if (keyParameter is null)
        {
            return;
        }

        var columnName = ResolveColumnName(keyParameter);
        var columnIndexes = FindKeyHeaderIndexes(table.Headers, columnName);
        if (columnIndexes.Count == 0)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.KeyHeaderNotFound,
                columnName));
        }

        var keyHeaders = columnIndexes.Select(i => table.Headers[i]).ToList();
        var quotedKeyHeaders = QuoteAndJoin(keyHeaders);
        var firstKeyColumnIndex = columnIndexes[0];

        var duplicates = new List<string>();
        var keyLeaves = FlattenKey(keyParameter);
        var hasCollectionInKey = keyLeaves.Any(x => CollectionTypeChecker.IsSupportedCollectionType(x.NamedTypeSymbol));
        var firstRowByKey = new Dictionary<IReadOnlyList<object?>, KeyRow>(KeyValueComparer.Instance);
        foreach (var row in table.Rows)
        {
            // 키 셀을 읽지 못한 행은 DataBodyChecker 가 이미 알렸다.
            var isKeyUnreadable = rowsWithUnreadableKey is not null && rowsWithUnreadableKey.Contains(row);
            if (isKeyUnreadable)
            {
                continue;
            }

            var keyValues = columnIndexes.Select(i => row.Data[i].Value).ToList();
            var keyCellAddress = row.Data[firstKeyColumnIndex].Address.ToUpperInvariant();
            var sheetRow = ExcelSheetProcessor.ParseCellAddress(keyCellAddress).Row;

            // LoadAsync 가 읽은 값으로 키 중복을 판정하므로 셀의 글자가 아니라 읽은 값으로 견준다.
            // 컬렉션이 든 키는 셀마다 읽은 값을 얻을 수 없어 글자로 견준다.
            IReadOnlyList<object?> key = keyValues;
            if (!hasCollectionInKey)
            {
                var context = CompatibilityContext.CreateNoCollect(metadataCatalogs, row.Data, firstKeyColumnIndex);
                keyParameter.CheckCompatibility(context);
                key = keyHeaders
                    .Select((header, i) => ReadKeyValue(keyLeaves[i], context.FindParsedCell(header)!))
                    .ToList();
            }

            firstRowByKey.TryGetValue(key, out var first);
            if (first is null)
            {
                firstRowByKey.Add(key, new KeyRow(sheetRow, keyValues));
                continue;
            }

            var quotedKeyValues = QuoteAndJoin(keyValues);
            if (!keyValues.SequenceEqual(first.KeyValues, StringComparer.Ordinal))
            {
                var quotedFirstKeyValues = QuoteAndJoin(first.KeyValues);
                quotedKeyValues = keyValues.Count == 1
                    ? quotedFirstKeyValues + ", " + quotedKeyValues
                    : "(" + quotedFirstKeyValues + "), (" + quotedKeyValues + ")";
            }

            duplicates.Add(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.KeyDuplicateFound,
                quotedKeyHeaders,
                quotedKeyValues,
                first.SheetRow,
                sheetRow));
        }

        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, duplicates));
        }
    }

    private static List<ParameterSchemaBase> FlattenKey(ParameterSchemaBase parameter)
    {
        if (parameter is not RecordParameterSchema record)
        {
            return [parameter];
        }

        return record.ParameterSchemata.SelectMany(FlattenKey).ToList();
    }

    private static object? ReadKeyValue(ParameterSchemaBase keyLeaf, CompatibilityContext.ParsedCell parsed)
    {
        if (parsed.Value is null)
        {
            return null;
        }

        return ColumnComparisonChecker.ComparableValueOf(keyLeaf, parsed.Value, nameof(KeyAttribute));
    }

    private static string ResolveColumnName(ParameterSchemaBase keyParameter)
    {
        if (keyParameter.TryGetAttributeValue<ColumnNameAttribute, string>(out var columnName))
        {
            return columnName;
        }

        return keyParameter.ParameterName.Name;
    }

    private static List<int> FindKeyHeaderIndexes(IReadOnlyList<string> headers, string name)
    {
        var prefix = name + ".";
        var indexes = new List<int>();
        for (var i = 0; i < headers.Count; i++)
        {
            var header = headers[i];
            if (string.Equals(header, name, StringComparison.Ordinal) || header.StartsWith(prefix, StringComparison.Ordinal))
            {
                indexes.Add(i);
            }
        }

        return indexes;
    }

    private static string QuoteAndJoin(List<string> names)
    {
        return string.Join(", ", names.Select(x => "'" + x + "'"));
    }

    private sealed record KeyRow(int SheetRow, List<string> KeyValues);

    private sealed class KeyValueComparer : IEqualityComparer<IReadOnlyList<object?>>
    {
        public static readonly KeyValueComparer Instance = new();

        public bool Equals(IReadOnlyList<object?>? x, IReadOnlyList<object?>? y)
        {
            if (x is null || y is null)
            {
                return x is null && y is null;
            }

            return x.SequenceEqual(y);
        }

        public int GetHashCode(IReadOnlyList<object?> obj)
        {
            var hash = default(HashCode);
            foreach (var value in obj)
            {
                hash.Add(value);
            }

            return hash.ToHashCode();
        }
    }

    private static readonly Action<ILogger, string, Exception?> LogError =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(0, nameof(LogError)), "{Message}");
}
