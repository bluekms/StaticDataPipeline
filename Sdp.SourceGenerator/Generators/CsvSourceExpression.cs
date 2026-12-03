using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

internal static class CsvSourceExpression
{
    public static string Build(string excelFileName, string sheetName)
    {
        return "new global::Sdp.Csv.CsvSource(" + SymbolDisplay.FormatLiteral(excelFileName, quote: true)
            + ", " + SymbolDisplay.FormatLiteral(sheetName, quote: true) + ")";
    }

    // [StaticDataRecord] 를 읽지 못하면 null 을 넘긴다. 그러면 문구에 Excel 파일과 시트가 빠진다.
    public static string BuildFor(INamedTypeSymbol recordSymbol)
    {
        var recordSource = TableFactoryPipeline.ExtractStaticDataRecordAttribute(recordSymbol);
        if (recordSource is null)
        {
            return "null";
        }

        return Build(recordSource.ExcelFileName, recordSource.SheetName);
    }
}
