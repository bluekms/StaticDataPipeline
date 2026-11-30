namespace Sdp.SourceGenerator.Generators;

internal static class ColumnComparisonNames
{
    private const string AttributeSuffix = "Attribute";

    public static ColumnComparisonKind KindOf(string attributeClassName)
    {
        return attributeClassName switch
        {
            SdpAttributeNames.GreaterThan => ColumnComparisonKind.GreaterThan,
            SdpAttributeNames.GreaterThanOrEqual => ColumnComparisonKind.GreaterThanOrEqual,
            SdpAttributeNames.LessThan => ColumnComparisonKind.LessThan,
            SdpAttributeNames.LessThanOrEqual => ColumnComparisonKind.LessThanOrEqual,
            _ => throw new InvalidOperationException(FormattableString.Invariant(
                $"'{attributeClassName}' is not a column comparison attribute.")),
        };
    }

    public static string ShortName(string attributeClassName)
    {
        return attributeClassName.Substring(0, attributeClassName.Length - AttributeSuffix.Length);
    }

    public static string ViolationOperator(ColumnComparisonKind kind)
    {
        return kind switch
        {
            ColumnComparisonKind.GreaterThan => "<=",
            ColumnComparisonKind.GreaterThanOrEqual => "<",
            ColumnComparisonKind.LessThan => ">=",
            ColumnComparisonKind.LessThanOrEqual => ">",
            _ => throw new InvalidOperationException(FormattableString.Invariant(
                $"Unhandled column comparison kind '{kind}'.")),
        };
    }

    public static ColumnComparisonKind MirrorOf(ColumnComparisonKind kind)
    {
        return kind switch
        {
            ColumnComparisonKind.GreaterThan => ColumnComparisonKind.LessThan,
            ColumnComparisonKind.GreaterThanOrEqual => ColumnComparisonKind.LessThanOrEqual,
            ColumnComparisonKind.LessThan => ColumnComparisonKind.GreaterThan,
            ColumnComparisonKind.LessThanOrEqual => ColumnComparisonKind.GreaterThanOrEqual,
            _ => throw new InvalidOperationException(FormattableString.Invariant(
                $"Unhandled column comparison kind '{kind}'.")),
        };
    }

    public static bool IsComparableKind(ScalarKind kind)
    {
        return kind
            is ScalarKind.Byte
            or ScalarKind.SByte
            or ScalarKind.Int16
            or ScalarKind.UInt16
            or ScalarKind.Int32
            or ScalarKind.UInt32
            or ScalarKind.Int64
            or ScalarKind.UInt64
            or ScalarKind.Single
            or ScalarKind.Double
            or ScalarKind.Decimal
            or ScalarKind.Char
            or ScalarKind.DateTime
            or ScalarKind.DateTimeOffset
            or ScalarKind.DateOnly
            or ScalarKind.TimeOnly
            or ScalarKind.TimeSpan
            or ScalarKind.Enum;
    }
}
