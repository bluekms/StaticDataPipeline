using System.Globalization;
using ExcelColumnExtractor.Resources;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Schemata;
using Sdp.Attributes;

namespace ExcelColumnExtractor.Exceptions;

// 데이터 작업자가 아는 것은 레코드가 아니라 Excel 파일과 시트이므로 레코드별 오류 앞에 둘을 적는다.
internal static class RecordErrorLine
{
    public static string Format(RecordSchema recordSchema, string errorMessage)
    {
        var attributeValues = recordSchema.GetAttributeValueList<StaticDataRecordAttribute>();
        var workbookName = attributeValues[0];
        var sheetName = attributeValues[1];

        return string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.RecordErrorLine,
            workbookName,
            sheetName,
            recordSchema.RecordName.FullName,
            errorMessage);
    }
}
