using System.Globalization;
using ExcelColumnExtractor.NameObjects;
using ExcelColumnExtractor.Resources;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;

namespace ExcelColumnExtractor.Scanners;

public class SheetBodyScanner
{
    public sealed record RowData(IReadOnlyList<CellData> Data);
    public sealed record BodyData(IReadOnlyList<RowData> Rows);

    public static BodyData Scan(
        ExcelSheetName excelSheetName,
        string startCell,
        IReadOnlySet<int> inspectedColumns,
        IReadOnlyDictionary<int, string> dateTimeFormatByColumn,
        ILogger logger)
    {
        List<RowData> rows = [];
        void ProcessBody(SheetBodyRow row)
        {
            rows.Add(new(row.Cells));
        }

        var processor = new ExcelSheetProcessor(ProcessBody, inspectedColumns, dateTimeFormatByColumn);
        processor.Process(excelSheetName, startCell, logger);

        var msg = string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.SheetScanned,
            excelSheetName.SheetName,
            rows.Count,
            excelSheetName.WorkbookName);
        LogTrace(logger, msg, null);

        return new(rows.AsReadOnly());
    }

    private static readonly Action<ILogger, string, Exception?> LogTrace =
        LoggerMessage.Define<string>(
            LogLevel.Trace, new EventId(1, nameof(SheetBodyScanner)), "{Message}");
}
