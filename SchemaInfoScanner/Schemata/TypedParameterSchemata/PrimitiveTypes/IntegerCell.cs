using System.Globalization;
using System.Numerics;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes;

internal static class IntegerCell
{
    public static bool TryParse<T>(string text, out T value)
        where T : struct, IBinaryInteger<T>
    {
        return T.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    // enum 셀의 숫자는 멤버 이름처럼 앞뒤 공백을 받지 않는다. 로더도 같은 NumberStyles 로 읽는다.
    public static bool TryParseWithoutWhiteSpace<T>(string text, out T value)
        where T : struct, IBinaryInteger<T>
    {
        return T.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }
}
