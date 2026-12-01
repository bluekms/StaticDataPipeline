using SchemaInfoScanner.Schemata.TypedParameterSchemata;

namespace ExcelColumnExtractor.Scanners;

public sealed record SheetBodyRow(IReadOnlyList<CellData> Cells);
