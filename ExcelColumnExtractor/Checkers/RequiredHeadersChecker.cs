using System.Globalization;
using ExcelColumnExtractor.Exceptions;
using ExcelColumnExtractor.Extensions;
using ExcelColumnExtractor.Mappings;
using ExcelColumnExtractor.NameObjects;
using ExcelColumnExtractor.Resources;
using ExcelColumnExtractor.Scanners;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Schemata;
using Sdp.Attributes;

namespace ExcelColumnExtractor.Checkers;

public static class RequiredHeadersChecker
{
    public sealed record RequiredHeader(string Header, int Index, int SheetColumn, string? DateTimeFormat);

    public sealed record RequiredHeaderMapping(string StartCell, IReadOnlyList<RequiredHeader> Headers);

    public static RequiredHeaderMap Check(
        RecordSchemaCatalog recordSchemaCatalog,
        ExcelSheetNameMap sheetNameMap,
        string? startCell,
        ILogger logger,
        List<ExtractionException.Failure>? deferredFailures = null)
    {
        var result = new Dictionary<RecordSchema, RequiredHeaderMapping>(recordSchemaCatalog.StaticDataRecordSchemata.Count);

        var failures = deferredFailures ?? new List<ExtractionException.Failure>();
        var missingWorkbookFailures = new Dictionary<string, ArgumentException>(StringComparer.Ordinal);
        foreach (var recordSchema in recordSchemaCatalog.StaticDataRecordSchemata)
        {
            var workbookName = recordSchema.GetAttributeValue<StaticDataRecordAttribute, string>(0);
            var isReportedWorkbook = missingWorkbookFailures.TryGetValue(workbookName, out var reportedFailure);
            if (isReportedWorkbook)
            {
                failures.Add(new(recordSchema, reportedFailure!, IsWorkbookFailure: true));
                continue;
            }

            var missingWorkbookMessage = sheetNameMap.DescribeMissingWorkbook(workbookName);
            if (missingWorkbookMessage is not null)
            {
                var missingWorkbookFailure = new ArgumentException(missingWorkbookMessage);
                missingWorkbookFailures.Add(workbookName, missingWorkbookFailure);
                failures.Add(new(recordSchema, missingWorkbookFailure, IsWorkbookFailure: true));
                if (deferredFailures is null)
                {
                    LogWorkbookError(logger, missingWorkbookMessage, null);
                }

                continue;
            }

            try
            {
                var excelSheetName = sheetNameMap.Get(recordSchema);
                EnsureSheetVisible(excelSheetName);

                var recordStartCell = StartCellResolver.Resolve(recordSchema, startCell, logger);

                var targetColumnIndexSet = ResolveRequiredHeaderMapping(
                    recordSchema,
                    recordSchemaCatalog,
                    excelSheetName,
                    recordStartCell,
                    logger);

                result.Add(recordSchema, targetColumnIndexSet);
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

        return deferredFailures is null && failures.Count > 0
            ? throw new ExtractionException(failures)
            : new(result);
    }

    private static void EnsureSheetVisible(ExcelSheetName excelSheetName)
    {
        if (!excelSheetName.IsHidden)
        {
            return;
        }

        throw new ArgumentException(Messages.SheetIsHidden);
    }

    private static RequiredHeaderMapping ResolveRequiredHeaderMapping(
        RecordSchema recordSchema,
        RecordSchemaCatalog recordSchemaCatalog,
        ExcelSheetName excelSheetName,
        string startCell,
        ILogger logger)
    {
        var sheetHeaders = SheetHeaderScanner.Scan(excelSheetName, startCell, logger);
        var standardHeaders = RecordFlattener.FlattenHeaders(
            recordSchema,
            recordSchemaCatalog,
            logger,
            sheetHeaders);

        var startAddress = ExcelSheetProcessor.ParseStartCell(startCell);

        return new(startCell, ComputeRequiredHeaders(standardHeaders, sheetHeaders, startAddress));
    }

    private static List<RequiredHeader> ComputeRequiredHeaders(
        IReadOnlyList<RecordFlattener.FlattenedHeader> standardHeaders,
        IReadOnlyList<string> sheetHeaders,
        ExcelSheetProcessor.CellAddress startAddress)
    {
        var startColumn = startAddress.Column;
        var requiredHeaders = new List<RequiredHeader>();
        var standardHeaderByIndex = new Dictionary<int, string>();
        var errors = new List<string>();
        foreach (var flattenedHeader in standardHeaders)
        {
            var standardHeader = flattenedHeader.Name;
            var index = IndexOf(sheetHeaders, standardHeader);

            // 강타입 래퍼 하위 호환: "Id" -> "Id.Value" 처럼 안쪽 파라미터 이름을 붙인 확장형도 받는다 (로더와 같은 규칙)
            var fallbackHeader = flattenedHeader.ExpandedName;
            if (fallbackHeader is not null)
            {
                var fallbackIndex = IndexOf(sheetHeaders, fallbackHeader);
                if (index is not -1 && fallbackIndex is not -1)
                {
                    var bothFormsMsg = string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.BrandedHeaderBothForms,
                        standardHeader,
                        fallbackHeader);

                    errors.Add(bothFormsMsg);
                    continue;
                }

                if (index is -1)
                {
                    index = fallbackIndex;
                }
            }

            if (index is -1)
            {
                var caseMismatchHeader = FindIgnoringCase(sheetHeaders, flattenedHeader, fallbackHeader);
                if (caseMismatchHeader is not null)
                {
                    errors.Add(string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.HeaderCaseSensitivity,
                        standardHeader,
                        caseMismatchHeader));
                    continue;
                }

                var notFoundLine = string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.RequiredHeaderNotFound,
                    standardHeader);
                var startCellLine = string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.HeaderRowStartCellLine,
                    ExcelSheetProcessor.ToAddress(startAddress.Column, startAddress.Row));
                var sheetHeadersLine = string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.SheetHeadersLine,
                    string.Join(", ", WithoutTrailingEmptyHeaders(sheetHeaders)));
                var recordHeadersLine = string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.RecordHeadersLine,
                    string.Join(", ", standardHeaders.Select(x => x.Name)));

                var notFoundMessage = string.Join(
                    Environment.NewLine,
                    notFoundLine,
                    startCellLine,
                    sheetHeadersLine,
                    recordHeadersLine);

                errors.Add(notFoundMessage);
                continue;
            }

            var sheetHeader = sheetHeaders[index];
            var sheetColumns = FindColumnsOfHeader(sheetHeaders, sheetHeader, startColumn);
            if (sheetColumns.Count > 1)
            {
                var headerCells = sheetColumns.Select(column => ExcelSheetProcessor.ToAddress(column, startAddress.Row));
                errors.Add(string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.DuplicateSheetHeader,
                    sheetHeader,
                    string.Join(", ", headerCells)));
                continue;
            }

            if (!standardHeaderByIndex.TryAdd(index, standardHeader))
            {
                errors.Add(string.Format(
                    CultureInfo.CurrentCulture,
                    Messages.Composite.DuplicateRequiredHeader,
                    standardHeaderByIndex[index],
                    standardHeader,
                    sheetHeader));
                continue;
            }

            requiredHeaders.Add(new(sheetHeader, index, startColumn + index, flattenedHeader.DateTimeFormat));
        }

        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(Environment.NewLine, errors));
        }

        return requiredHeaders;
    }

    // 헤더 행은 시트에서 내용이 있는 가장 오른쪽 컬럼까지 읽히므로 헤더가 끝난 뒤의 비어 있는 셀이 딸려 온다.
    private static List<string> WithoutTrailingEmptyHeaders(IReadOnlyList<string> sheetHeaders)
    {
        var count = sheetHeaders.Count;
        while (count > 0 && string.IsNullOrEmpty(sheetHeaders[count - 1]))
        {
            count--;
        }

        return sheetHeaders.Take(count).ToList();
    }

    private static string? FindIgnoringCase(
        IReadOnlyList<string> sheetHeaders,
        RecordFlattener.FlattenedHeader flattenedHeader,
        string? fallbackHeader)
    {
        foreach (var sheetHeader in sheetHeaders)
        {
            if (string.Equals(sheetHeader, flattenedHeader.Name, StringComparison.OrdinalIgnoreCase))
            {
                return sheetHeader;
            }

            if (fallbackHeader is not null &&
                string.Equals(sheetHeader, fallbackHeader, StringComparison.OrdinalIgnoreCase))
            {
                return sheetHeader;
            }
        }

        return null;
    }

    private static List<int> FindColumnsOfHeader(IReadOnlyList<string> sheetHeaders, string header, int startColumn)
    {
        var columns = new List<int>();
        for (var i = 0; i < sheetHeaders.Count; i++)
        {
            if (string.Equals(sheetHeaders[i], header, StringComparison.Ordinal))
            {
                columns.Add(startColumn + i);
            }
        }

        return columns;
    }

    private static int IndexOf(IReadOnlyList<string> list, string value)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], value, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    private static readonly Action<ILogger, string, Exception?> LogError =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(0, nameof(LogError)), "{Message}");

    private static readonly Action<ILogger, string, Exception?> LogWorkbookError =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(0, nameof(LogWorkbookError)), "{ErrorMessage}");
}
