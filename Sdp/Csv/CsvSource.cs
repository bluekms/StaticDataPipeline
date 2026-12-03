using System.Globalization;
using Sdp.Resources;

namespace Sdp.Csv;

// [StaticDataRecord] 에 적은 Excel 파일과 시트다. CSV 는 추출기가 만든 것이라 로드 오류는 고칠 곳인 Excel 을 가리킨다.
public sealed class CsvSource(string excelFileName, string sheetName)
{
    public string ExcelFileName { get; } = excelFileName;

    public string SheetName { get; } = sheetName;

    internal static string LabelOf(CsvSource? source)
    {
        if (source is null)
        {
            return string.Empty;
        }

        return string.Format(CultureInfo.CurrentCulture, Messages.Composite.SourceLabel, source.ExcelFileName, source.SheetName);
    }
}
