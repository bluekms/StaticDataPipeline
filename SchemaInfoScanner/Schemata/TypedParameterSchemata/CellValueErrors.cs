using System.Globalization;
using SchemaInfoScanner.Resources;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata;

internal static class CellValueErrors
{
    // 형식 문자열만으로는 어떻게 적어야 하는지 알기 어려워서 이 값들을 그 형식으로 찍어 예로 보인다.
    public static readonly DateTime SampleDateTime = new(2026, 1, 2, 13, 4, 5);
    public static readonly DateOnly SampleDateOnly = DateOnly.FromDateTime(SampleDateTime);
    public static readonly TimeOnly SampleTimeOnly = TimeOnly.FromDateTime(SampleDateTime);
    public static readonly DateTimeOffset SampleDateTimeOffset = new(SampleDateTime, TimeSpan.FromHours(9));
    public static readonly TimeSpan SampleTimeSpan = new(3, 4, 5, 6);

    public static InvalidOperationException CannotRead(CellData cell, string columnName, string typeName)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.InvalidCellValue,
            cell.Value,
            cell.Address,
            typeName,
            columnName));
    }

    public static InvalidOperationException CannotReadInFormat(
        CellData cell,
        string columnName,
        string typeName,
        string format,
        IFormattable sample)
    {
        var example = ExampleOf(sample, format);
        if (example is null)
        {
            return new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.InvalidCellValueFormat,
                cell.Value,
                cell.Address,
                typeName,
                format,
                columnName));
        }

        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.InvalidCellValueFormatExample,
            cell.Value,
            cell.Address,
            typeName,
            format,
            columnName,
            example));
    }

    public static InvalidOperationException PatternMismatch(CellData cell, string columnName, string pattern)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.InvalidCellValueWithPattern,
            cell.Value,
            cell.Address,
            pattern,
            columnName));
    }

    public static InvalidOperationException NotEnumMember(CellData cell, string columnName, string enumName, bool isKey)
    {
        var format = isKey
            ? Messages.Composite.InvalidCellValueForKeyEnum
            : Messages.Composite.InvalidCellValueForEnum;

        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            format,
            cell.Value,
            cell.Address,
            enumName,
            columnName));
    }

    public static InvalidOperationException EmptyElement(CellData cell, string columnName)
    {
        return new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.SingleColumnCellEmptyValue,
            cell.Address,
            columnName));
    }

    // 파라미터 이름과 실제 값을 넘기면 런타임이 문구 뒤에 "(Parameter '...')" 와 "Actual value was ..." 를 덧붙이므로 문구만 넘긴다.
    public static ArgumentOutOfRangeException ValueOutOfRange(
        CellData cell,
        string columnName,
        string value,
        string min,
        string max)
    {
        var message = string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.ValueOutOfRange,
            value,
            min,
            max,
            cell.Address,
            columnName);

        return new ArgumentOutOfRangeException(null, message);
    }

    public static ArgumentOutOfRangeException CountOutOfRange(
        CellData cell,
        string columnName,
        int count,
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

    private static string? ExampleOf(IFormattable sample, string format)
    {
        try
        {
            return sample.ToString(format, CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
