using Microsoft.CodeAnalysis;

namespace SchemaInfoScanner;

internal static class TypeSymbolDisplay
{
    // 문구에는 타입을 선언에 적은 꼴(int, string, FrozenSet<int>)로 적는다. Name 은 Int32, String, FrozenSet 을 돌려준다.
    private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.MinimallyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static string DisplayName(this ITypeSymbol symbol)
    {
        return symbol.ToDisplayString(Format);
    }
}
