using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Sdp.Resources;

namespace Sdp.Csv;

public static class CsvLoader
{
    public static async Task<ImmutableArray<TRecord>> LoadAsync<TRecord>(
        string filePath,
        Func<CsvHeaderIndex, string[], TRecord> mapFromCsvRow,
        Func<CsvHeaderIndex, string[], bool>? isEmptyRow = null,
        CsvSource? source = null)
    {
        var content = await File.ReadAllTextAsync(filePath).ConfigureAwait(false);

        return Parse(content, mapFromCsvRow, filePath, isEmptyRow, source);
    }

    public static ImmutableArray<TRecord> Parse<TRecord>(
        string csvContent,
        Func<CsvHeaderIndex, string[], TRecord> mapFromCsvRow,
        string? filePath = null,
        Func<CsvHeaderIndex, string[], bool>? isEmptyRow = null,
        CsvSource? source = null)
    {
        var locationLabel = LocationLabel(filePath, source);

        // File.ReadAllTextAsync 는 맨 앞의 BOM 을 떼지만, 바이트를 직접 디코딩한 내용에는 남아 첫 헤더 이름에 붙는다.
        if (csvContent.Length > 0 && csvContent[0] == '\uFEFF')
        {
            csvContent = csvContent.Substring(1);
        }

        var rows = ParseCsvContent(csvContent, locationLabel);
        if (rows.Count == 0)
        {
            return [];
        }

        var headers = new CsvHeaderIndex(rows[0], filePath, source);
        var headerCellCount = rows[0].Length;

        var builder = ImmutableArray.CreateBuilder<TRecord>(rows.Count - 1);

        for (var i = 1; i < rows.Count; i++)
        {
            var values = rows[i];
            if (values.Length == 1 && string.IsNullOrWhiteSpace(values[0]))
            {
                continue;
            }

            try
            {
                // 값이 부족한 경우
                if (values.Length < headerCellCount)
                {
                    throw new InvalidOperationException(string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.CsvRowValueCountShortage,
                        values.Length,
                        headerCellCount));
                }

                if (isEmptyRow is not null && isEmptyRow(headers, values))
                {
                    continue;
                }

                builder.Add(mapFromCsvRow(headers, values));
            }
            catch (CsvHeaderException ex)
            {
                var recordName = typeof(TRecord).Name;
                var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.CsvHeaderError, locationLabel, recordName, ex.Message);
                if (source is not null)
                {
                    message = string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.CsvHeaderErrorWithSource,
                        source.ExcelFileName,
                        source.SheetName,
                        recordName,
                        ex.Message);
                }

                throw new InvalidOperationException(message, ex);
            }
            catch (Exception ex)
            {
                var location = RowLocation(filePath, source, i + 1, typeof(TRecord).Name);
                throw new InvalidOperationException(
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.CsvRowParseError,
                        location,
                        ex.Message),
                    ex);
            }
        }

        builder.Capacity = builder.Count;

        return builder.MoveToImmutable();
    }

    // 추출기(BodyColumnAggregator)가 레코드의 컬럼이 모두 비어 있는 행을 버리는 규칙과 같아야 한다.
    public static bool IsEmptyRow(CsvHeaderIndex headers, string[] values, string[] columns, string[] columnPrefixes)
    {
        var anyColumnPresent = false;
        foreach (var column in columns)
        {
            if (!headers.Contains(column))
            {
                continue;
            }

            anyColumnPresent = true;
            if (values[headers[column]].Length > 0)
            {
                return false;
            }
        }

        foreach (var prefix in columnPrefixes)
        {
            foreach (var name in headers.ColumnNames)
            {
                if (!name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                anyColumnPresent = true;
                if (values[headers[name]].Length > 0)
                {
                    return false;
                }
            }
        }

        return anyColumnPresent;
    }

    private static List<string[]> ParseCsvContent(string content, string locationLabel)
    {
        var rows = new List<string[]>();
        var values = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        var rowHasQuotedValue = false;
        var i = 0;

        while (i < content.Length)
        {
            var c = content[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"')
                    {
                        sb.Append('"');
                        i += 2;
                    }
                    else
                    {
                        inQuotes = false;
                        i++;
                        if (i < content.Length && content[i] is not (',' or '\r' or '\n'))
                        {
                            throw new InvalidOperationException(locationLabel + string.Format(
                                CultureInfo.CurrentCulture,
                                Messages.Composite.CsvTextAfterClosingQuote,
                                rows.Count + 1));
                        }
                    }
                }
                else
                {
                    // 따옴표 안의 개행(CRLF 포함)은 RFC 4180 대로 원문 그대로 보존
                    sb.Append(c);
                    i++;
                }
            }
            else
            {
                if (c == '"')
                {
                    if (sb.Length > 0)
                    {
                        throw new InvalidOperationException(locationLabel + string.Format(
                            CultureInfo.CurrentCulture,
                            Messages.Composite.CsvQuoteInUnquotedValue,
                            rows.Count + 1));
                    }

                    inQuotes = true;
                    rowHasQuotedValue = true;
                    i++;
                }
                else if (c == ',')
                {
                    values.Add(sb.ToString());
                    sb.Clear();
                    i++;
                }
                else if (c == '\r')
                {
                    values.Add(sb.ToString());
                    rows.Add(values.ToArray());
                    values.Clear();
                    sb.Clear();
                    rowHasQuotedValue = false;
                    i++;
                    if (i < content.Length && content[i] == '\n')
                    {
                        i++;
                    }
                }
                else if (c == '\n')
                {
                    values.Add(sb.ToString());
                    rows.Add(values.ToArray());
                    values.Clear();
                    sb.Clear();
                    rowHasQuotedValue = false;
                    i++;
                }
                else
                {
                    sb.Append(c);
                    i++;
                }
            }
        }

        // 따옴표가 닫히지 않은 채 끝난 경우
        if (inQuotes)
        {
            throw new InvalidOperationException(locationLabel + Messages.CsvUnterminatedQuote);
        }

        if (sb.Length > 0 || values.Count > 0 || rowHasQuotedValue)
        {
            values.Add(sb.ToString());
            rows.Add(values.ToArray());
        }

        return rows;
    }

    // Excel 파일과 시트를 알면 그것으로, 모르면(CsvLoader 를 직접 부른 경우) CSV 파일 이름으로 가리킨다.
    internal static string LocationLabel(string? filePath, CsvSource? source)
    {
        if (source is not null)
        {
            return CsvSource.LabelOf(source);
        }

        if (filePath is null)
        {
            return string.Empty;
        }

        return string.Format(CultureInfo.CurrentCulture, Messages.Composite.CsvFileLabel, Path.GetFileName(filePath));
    }

    private static string RowLocation(string? filePath, CsvSource? source, int row, string recordName)
    {
        if (source is not null)
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.CsvRowWithSource,
                source.ExcelFileName,
                source.SheetName,
                recordName,
                row);
        }

        if (filePath is not null)
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.CsvRowWithFile,
                Path.GetFileName(filePath),
                row,
                recordName);
        }

        return string.Format(CultureInfo.CurrentCulture, Messages.Composite.CsvRowWithoutFile, row, recordName);
    }
}
