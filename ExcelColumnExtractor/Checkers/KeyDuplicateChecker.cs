using System.Globalization;
using ExcelColumnExtractor.Aggregator;
using ExcelColumnExtractor.Exceptions;
using ExcelColumnExtractor.Mappings;
using ExcelColumnExtractor.Resources;
using ExcelColumnExtractor.Scanners;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Schemata;
using Sdp.Attributes;

namespace ExcelColumnExtractor.Checkers;

public static class KeyDuplicateChecker
{
    public static void Check(ExtractedTableMap extractedTableMap, ILogger<Program> logger)
    {
        var failures = new List<ExtractionException.Failure>();

        foreach (var (recordSchema, table) in extractedTableMap.SortedTables)
        {
            try
            {
                CheckTable(recordSchema, table);
            }
            catch (Exception e)
            {
                failures.Add(new(recordSchema, e));
                var exceptionForLog = InputFailure.ExceptionForLog(e);
                LogError(logger, RecordErrorLine.Format(recordSchema, e.Message), exceptionForLog);
            }
        }

        if (failures.Count > 0)
        {
            throw new ExtractionException(failures);
        }
    }

    private static void CheckTable(RecordSchema recordSchema, BodyColumnAggregator.ExtractedTable table)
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
        var firstRowByKey = new Dictionary<IReadOnlyList<string>, int>(KeyValueComparer.Instance);
        foreach (var row in table.Rows)
        {
            var keyValues = columnIndexes.Select(i => row.Data[i].Value).ToList();
            var keyCellAddress = row.Data[firstKeyColumnIndex].Address.ToUpperInvariant();
            var sheetRow = ExcelSheetProcessor.ParseCellAddress(keyCellAddress).Row;
            var isDuplicate = firstRowByKey.TryGetValue(keyValues, out var firstRow);
            if (!isDuplicate)
            {
                firstRowByKey.Add(keyValues, sheetRow);
                continue;
            }

            duplicates.Add(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.KeyDuplicateFound,
                quotedKeyHeaders,
                QuoteAndJoin(keyValues),
                firstRow,
                sheetRow));
        }

        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, duplicates));
        }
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

    private sealed class KeyValueComparer : IEqualityComparer<IReadOnlyList<string>>
    {
        public static readonly KeyValueComparer Instance = new();

        public bool Equals(IReadOnlyList<string>? x, IReadOnlyList<string>? y)
        {
            if (x is null || y is null)
            {
                return x is null && y is null;
            }

            return x.SequenceEqual(y, StringComparer.Ordinal);
        }

        public int GetHashCode(IReadOnlyList<string> obj)
        {
            var hash = default(HashCode);
            foreach (var value in obj)
            {
                hash.Add(value, StringComparer.Ordinal);
            }

            return hash.ToHashCode();
        }
    }

    private static readonly Action<ILogger, string, Exception?> LogError =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(0, nameof(LogError)), "{Message}");
}
