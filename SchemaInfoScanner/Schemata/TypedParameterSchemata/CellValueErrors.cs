using System.Globalization;
using SchemaInfoScanner.Resources;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata;

internal static class CellValueErrors
{
    public static InvalidOperationException CannotRead(CellData cell, string typeName)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.InvalidCellValue,
            cell.Value,
            cell.Address,
            typeName));
    }

    public static InvalidOperationException CannotReadInFormat(CellData cell, string typeName, string format)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.InvalidCellValueFormat,
            cell.Value,
            cell.Address,
            typeName,
            format));
    }

    // 파라미터 이름과 실제 값을 넘기면 런타임이 문구 뒤에 "(Parameter '...')" 와 "Actual value was ..." 를 덧붙이므로 문구만 넘긴다.
    public static ArgumentOutOfRangeException ValueOutOfRange(CellData cell, string value, string min, string max)
    {
        var message = string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.ValueOutOfRange,
            value,
            min,
            max,
            cell.Address);

        return new ArgumentOutOfRangeException(null, message);
    }

    public static ArgumentOutOfRangeException CountOutOfRange(
        CellData cell,
        int count,
        string columnName,
        int minCount,
        int maxCount)
    {
        var message = minCount == maxCount
            ? string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.CountNotExact,
                cell.Address,
                count,
                columnName,
                minCount)
            : string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.CountOutOfRange,
                cell.Address,
                count,
                columnName,
                minCount,
                maxCount);

        return new ArgumentOutOfRangeException(null, message);
    }
}
