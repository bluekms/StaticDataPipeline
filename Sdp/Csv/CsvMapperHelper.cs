using System.Globalization;
using Sdp.Resources;

namespace Sdp.Csv;

public static class CsvMapperHelper
{
    // 형식 오류에 보이는 예. 추출기(CellValueErrors)가 쓰는 예와 같은 값이어야 한다.
    private static readonly DateTime SampleDateTime = new(2026, 1, 2, 13, 4, 5);
    private static readonly DateTimeOffset SampleDateTimeOffset = new(2026, 1, 2, 13, 4, 5, TimeSpan.FromHours(9));
    private static readonly TimeSpan SampleTimeSpan = new(3, 4, 5, 6);

    public static bool ParseBool(string value, string column)
    {
        var parsed = bool.TryParse(value, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "bool", column);
        }

        return result;
    }

    public static byte ParseByte(string value, string column)
    {
        var parsed = byte.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "byte", column);
        }

        return result;
    }

    public static sbyte ParseSByte(string value, string column)
    {
        var parsed = sbyte.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "sbyte", column);
        }

        return result;
    }

    public static short ParseInt16(string value, string column)
    {
        var parsed = short.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "short", column);
        }

        return result;
    }

    public static ushort ParseUInt16(string value, string column)
    {
        var parsed = ushort.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "ushort", column);
        }

        return result;
    }

    public static int ParseInt32(string value, string column)
    {
        var parsed = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "int", column);
        }

        return result;
    }

    public static uint ParseUInt32(string value, string column)
    {
        var parsed = uint.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "uint", column);
        }

        return result;
    }

    public static long ParseInt64(string value, string column)
    {
        var parsed = long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "long", column);
        }

        return result;
    }

    public static ulong ParseUInt64(string value, string column)
    {
        var parsed = ulong.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "ulong", column);
        }

        return result;
    }

    public static float ParseSingle(string value, string column)
    {
        var parsed = float.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "float", column);
        }

        return result;
    }

    public static double ParseDouble(string value, string column)
    {
        var parsed = double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "double", column);
        }

        return result;
    }

    public static decimal ParseDecimal(string value, string column)
    {
        var parsed = decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "decimal", column);
        }

        return result;
    }

    public static char ParseChar(string value, string column)
    {
        var parsed = char.TryParse(value, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "char", column);
        }

        return result;
    }

    public static Guid ParseGuid(string value, string column)
    {
        var parsed = Guid.TryParse(value, out var result);
        if (!parsed)
        {
            throw InvalidCell(value, "Guid", column);
        }

        return result;
    }

    public static DateTime ParseDateTime(string value, string format, string column)
    {
        var parsed = DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result);
        if (!parsed)
        {
            throw InvalidFormattedCell(value, "DateTime", format, column, SampleDateTime);
        }

        return result;
    }

    public static DateTimeOffset ParseDateTimeOffset(string value, string format, string column)
    {
        var parsed = DateTimeOffset.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result);
        if (!parsed)
        {
            throw InvalidFormattedCell(value, "DateTimeOffset", format, column, SampleDateTimeOffset);
        }

        return result;
    }

    public static TimeSpan ParseTimeSpan(string value, string format, string column)
    {
        var parsed = TimeSpan.TryParseExact(value, format, CultureInfo.InvariantCulture, out var result);
        if (!parsed)
        {
            throw InvalidFormattedCell(value, "TimeSpan", format, column, SampleTimeSpan);
        }

        return result;
    }

#if NET6_0_OR_GREATER
    public static DateOnly ParseDateOnly(string value, string format, string column)
    {
        var parsed = DateOnly.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result);
        if (!parsed)
        {
            throw InvalidFormattedCell(value, "DateOnly", format, column, DateOnly.FromDateTime(SampleDateTime));
        }

        return result;
    }

    public static TimeOnly ParseTimeOnly(string value, string format, string column)
    {
        var parsed = TimeOnly.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result);
        if (!parsed)
        {
            throw InvalidFormattedCell(value, "TimeOnly", format, column, TimeOnly.FromDateTime(SampleDateTime));
        }

        return result;
    }
#endif

    public static Exception UndefinedEnumMember(string value, string enumName, string column)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.CellEnumMemberUndefined, value, enumName, column);

        return new ArgumentException(message);
    }

    public static Exception UndefinedEnumMemberOrInteger(string value, string enumName, string column, string underlyingTypeName)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.CellEnumMemberOrIntegerUndefined, value, enumName, column, underlyingTypeName);

        return new ArgumentException(message);
    }

    // 런타임이 문구 뒤에 붙이는 Parameter, Actual value 줄이 나오지 않도록 파라미터 이름과 값을 예외에 넘기지 않는다.
    public static Exception ValueOutOfRange(string column, string min, string max, object value)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedValueOutOfRange, column, min, max, Display(value));

        return new ArgumentOutOfRangeException(message, (Exception?)null);
    }

    public static Exception PatternMismatch(string value, string column, string pattern)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedValuePatternMismatch, value, column, pattern);

        return new ArgumentException(message);
    }

    public static Exception NotGreaterThan(string column, string value, string otherColumn, string otherValue)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedNotGreaterThan, column, value, otherColumn, otherValue);

        return new ArgumentException(message);
    }

    public static Exception NotGreaterThanOrEqual(string column, string value, string otherColumn, string otherValue)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedNotGreaterThanOrEqual, column, value, otherColumn, otherValue);

        return new ArgumentException(message);
    }

    public static Exception NotLessThan(string column, string value, string otherColumn, string otherValue)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedNotLessThan, column, value, otherColumn, otherValue);

        return new ArgumentException(message);
    }

    public static Exception NotLessThanOrEqual(string column, string value, string otherColumn, string otherValue)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedNotLessThanOrEqual, column, value, otherColumn, otherValue);

        return new ArgumentException(message);
    }

    // enum 의 순서는 선언에 있고 셀의 멤버 이름에는 보이지 않아, 두 컬럼 비교의 오류에 견준 정수를 함께 적는다. 추출기도 이 문구를 쓴다.
    public static string EnumCellText(string cell, string underlyingValue)
    {
        return cell == underlyingValue ? cell : cell + "=" + underlyingValue;
    }

    public static Exception CountOutOfRange(string name, int min, int max, int actualCount)
    {
        var format = min == max
            ? Messages.Composite.MappedCountNotExact
            : Messages.Composite.MappedCountOutOfRange;
        var message = string.Format(CultureInfo.CurrentCulture, format, name, min, max, actualCount);

        return new ArgumentException(message);
    }

    public static Exception DuplicateSetValue(object? value, string name)
    {
        return DuplicateSetValue([Display(value)], name);
    }

    // 원소가 강타입 래퍼나 중첩 레코드면 생성 코드가 안쪽 값을 하나씩 풀어 넘긴다.
    public static Exception DuplicateSetValue(string[] values, string name)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedDuplicateSetValue, Quoted(values), name);

        return new ArgumentException(message);
    }

    public static Exception DuplicateDictionaryKey(object? key, string name)
    {
        return DuplicateDictionaryKey([Display(key)], name);
    }

    public static Exception DuplicateDictionaryKey(string[] keyValues, string name)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedDuplicateDictionaryKey, Quoted(keyValues), name);

        return new ArgumentException(message);
    }

    // 'a', 'b' 꼴. 추출기가 복합 키의 컬럼과 값을 적는 모양과 같다.
    internal static string Quoted(string[] values)
    {
        return string.Join(", ", values.Select(static value => "'" + value + "'"));
    }

    public static Exception NonContiguousIndex(int index, int maxIndex, string name)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedNonContiguousIndex, index, maxIndex, name);

        return new CsvHeaderException(message);
    }

    public static Exception ColumnExceedsLength(string column, int length, string name)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MappedColumnExceedsLength, column, length, name);

        return new CsvHeaderException(message);
    }

    public static Exception MapperNotSupported(string typeName)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.MapperNotSupported, typeName);

        return new NotSupportedException(message);
    }

    private static FormatException InvalidCell(string value, string typeName, string column)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.CellValueInvalid, value, typeName, column);

        return new FormatException(message);
    }

    private static FormatException InvalidFormattedCell(string value, string typeName, string format, string column, IFormattable sample)
    {
        var example = ExampleOf(sample, format);
        if (example is null)
        {
            var messageWithoutExample = string.Format(CultureInfo.CurrentCulture, Messages.Composite.CellValueInvalidFormat, value, typeName, format, column);

            return new FormatException(messageWithoutExample);
        }

        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.CellValueInvalidFormatExample, value, typeName, format, column, example);

        return new FormatException(message);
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

    private static string Display(object? value)
    {
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }
}
