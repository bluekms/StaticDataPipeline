using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal sealed record ParameterAnalysis(
    string Name,
    string ColumnName,
    ITypeSymbol Type,
    ScalarKind Kind,
    bool IsNullable,
    bool IsKey,
    string? NullString,
    string? DateTimeFormat,
    string? TimeSpanFormat,
    RangeInfo? Range,
    string? RegexPattern,
    NestedRecordInfo? Nested,
    CollectionInfo? Collection,
    bool HasUnsupportedAttribute,
    bool HasLengthAttribute,
    bool HasSingleColumnCollectionAttribute,
    bool IsIgnored,
    ImmutableArray<ColumnComparisonInfo> Comparisons,
    string? NullArgumentAttribute = null,
    bool IsForeignKey = false,
    bool IsBrandingValue = false)
{
    public bool IsCollection => Collection is not null;

    public bool IsRecord => Nested is not null;

    public ScalarKind EffectiveKind => Collection is { } collection ? collection.ElementKind : Kind;

    public ITypeSymbol EffectiveType => Collection is { } collection ? collection.ElementType : Type;

    public static ParameterAnalysis Ignored(string name, string columnName, ITypeSymbol type)
    {
        return new ParameterAnalysis(
            name,
            columnName,
            type,
            ScalarKind.Unsupported,
            IsNullable: false,
            IsKey: false,
            NullString: null,
            DateTimeFormat: null,
            TimeSpanFormat: null,
            Range: null,
            RegexPattern: null,
            Nested: null,
            Collection: null,
            HasUnsupportedAttribute: false,
            HasLengthAttribute: false,
            HasSingleColumnCollectionAttribute: false,
            IsIgnored: true,
            Comparisons: ImmutableArray<ColumnComparisonInfo>.Empty);
    }
}

internal sealed record NestedRecordInfo(
    INamedTypeSymbol Symbol,
    ImmutableArray<ParameterAnalysis> Parameters)
{
    // 강타입 래퍼 — 예: record ItemId(long Value).
    // 레코드를 감싼 체인(예: record Middle(Inner Inner))은 강타입 래퍼가 아니다 — 마지막 단일 값 세그먼트만 축약 가능.
    public bool IsTypeBrandingRecord
        => Parameters.Length == 1
           && Parameters[0].Nested is null
           && Parameters[0].Collection is null
           && Parameters[0].Kind != ScalarKind.Unsupported;
}

internal sealed record CollectionInfo(
    CollectionKind Kind,
    int Length,
    ITypeSymbol ElementType,
    ScalarKind ElementKind,
    NestedRecordInfo? ValueNested,
    ITypeSymbol? KeyType,
    ScalarKind KeyKind,
    string? Separator,
    int? MinLength,
    int? MaxLength,
    NestedRecordInfo? ElementNested = null,
    bool IsLengthRange = false);

internal enum CollectionKind
{
    ImmutableArray,
    FrozenSet,
    FrozenDictionary,
    SingleColumnImmutableArray,
    SingleColumnFrozenSet,
}

internal sealed record RangeInfo(
    object? Minimum,
    object? Maximum,
    RangeArgKind ArgKind);

internal enum RangeArgKind
{
    Numeric,
    String,
}

internal sealed record ColumnComparisonInfo(ColumnComparisonKind Kind, string OtherParameterName);

internal enum ColumnComparisonKind
{
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
}
