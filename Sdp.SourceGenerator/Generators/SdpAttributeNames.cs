using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

// UnitTest SdpAttributeNamesGuardTests로 이 상수가 실제 Attribute 와 이름이 같은 것을 확인
internal static class SdpAttributeNames
{
    public const string Namespace = "Sdp.Attributes";
    public const string StaticDataRecord = "StaticDataRecordAttribute";
    public const string StaticDataRecordMetadataName = Namespace + "." + StaticDataRecord;
    public const string ColumnName = "ColumnNameAttribute";
    public const string Key = "KeyAttribute";
    public const string NoKeyIndex = "NoKeyIndexAttribute";
    public const string NullString = "NullStringAttribute";
    public const string DateTimeFormat = "DateTimeFormatAttribute";
    public const string TimeSpanFormat = "TimeSpanFormatAttribute";
    public const string Range = "RangeAttribute";
    public const string RegularExpression = "RegularExpressionAttribute";
    public const string Length = "LengthAttribute";
    public const string SingleColumnCollection = "SingleColumnCollectionAttribute";
    public const string CountRange = "CountRangeAttribute";
    public const string ForeignKey = "ForeignKeyAttribute";
    public const string SwitchForeignKey = "SwitchForeignKeyAttribute";
    public const string Ignore = "IgnoreAttribute";
    public const string GreaterThan = "GreaterThanAttribute";
    public const string GreaterThanOrEqual = "GreaterThanOrEqualAttribute";
    public const string LessThan = "LessThanAttribute";
    public const string LessThanOrEqual = "LessThanOrEqualAttribute";
    public const string Interval = "IntervalAttribute";

    public static bool IsSdpAttribute(AttributeData attr)
        => attr.AttributeClass?.ContainingNamespace?.ToDisplayString() == Namespace;
}
