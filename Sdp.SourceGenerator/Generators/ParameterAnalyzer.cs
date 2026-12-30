using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal static class ParameterAnalyzer
{
    private const string DefaultSingleColumnSeparator = ",";

    internal static ImmutableArray<ParameterAnalysis> CollectParameters(
        IMethodSymbol ctor,
        CancellationToken cancellationToken)
    {
        var visiting = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        return AnalyzeParameters(ctor, visiting, cancellationToken);
    }

    private static ImmutableArray<ParameterAnalysis> AnalyzeParameters(
        IMethodSymbol ctor,
        HashSet<INamedTypeSymbol> visiting,
        CancellationToken cancellationToken)
    {
        var builder = ImmutableArray.CreateBuilder<ParameterAnalysis>(ctor.Parameters.Length);

        foreach (var param in ctor.Parameters)
        {
            cancellationToken.ThrowIfCancellationRequested();
            builder.Add(AnalyzeParameter(param, visiting, cancellationToken));
        }

        return builder.MoveToImmutable();
    }

    private static ParameterAnalysis AnalyzeParameter(
        IParameterSymbol param,
        HashSet<INamedTypeSymbol> visiting,
        CancellationToken cancellationToken)
    {
        var columnName = param.Name;
        var isKey = false;
        var isForeignKey = false;
        string? nullString = null;
        string? dateTimeFormat = null;
        string? timeSpanFormat = null;
        RangeInfo? range = null;
        string? regexPattern = null;
        string? singleColumnSeparator = null;
        int? minLength = null;
        int? maxLength = null;
        var isLengthRange = false;
        var hasUnsupportedAttribute = false;
        var hasLengthAttribute = false;
        var hasSingleColumnCollectionAttribute = false;
        var isIgnored = false;
        string? nullArgumentAttribute = null;
        var comparisons = ImmutableArray.CreateBuilder<ColumnComparisonInfo>();

        foreach (var attr in param.GetAttributes())
        {
            var attrClass = attr.AttributeClass;
            if (attrClass is null)
            {
                continue;
            }

            var namespaceName = attrClass.ContainingNamespace?.ToDisplayString();
            if (namespaceName != SdpAttributeNames.Namespace)
            {
                continue;
            }

            switch (attrClass.Name)
            {
                case SdpAttributeNames.ColumnName:
                {
                    if (attr.ConstructorArguments.Length > 0 &&
                        attr.ConstructorArguments[0].Value is string name)
                    {
                        columnName = name;
                    }

                    break;
                }

                case SdpAttributeNames.Key:
                {
                    isKey = true;
                    break;
                }

                case SdpAttributeNames.NullString:
                {
                    if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].IsNull)
                    {
                        nullArgumentAttribute ??= nameof(SdpAttributeNames.NullString);
                    }

                    if (attr.ConstructorArguments.Length > 0 &&
                        attr.ConstructorArguments[0].Value is string nullStringValue)
                    {
                        nullString = nullStringValue;
                    }

                    break;
                }

                case SdpAttributeNames.DateTimeFormat:
                {
                    if (attr.ConstructorArguments.Length > 0 &&
                        attr.ConstructorArguments[0].Value is string format)
                    {
                        dateTimeFormat = format;
                    }

                    break;
                }

                case SdpAttributeNames.TimeSpanFormat:
                {
                    if (attr.ConstructorArguments.Length > 0 &&
                        attr.ConstructorArguments[0].Value is string format)
                    {
                        timeSpanFormat = format;
                    }

                    break;
                }

                case SdpAttributeNames.Range:
                {
                    range = ExtractRangeInfo(attr);
                    break;
                }

                case SdpAttributeNames.RegularExpression:
                {
                    if (attr.ConstructorArguments.Length > 0 &&
                        attr.ConstructorArguments[0].Value is string pattern)
                    {
                        regexPattern = pattern;
                    }

                    break;
                }

                case SdpAttributeNames.Length:
                {
                    hasLengthAttribute = true;
                    var lengthArguments = attr.ConstructorArguments;
                    if (lengthArguments.Length == 1 && lengthArguments[0].Value is int exactLength)
                    {
                        minLength = exactLength;
                        maxLength = exactLength;
                    }
                    else if (lengthArguments.Length == 2 &&
                             lengthArguments[0].Value is int minimumLength &&
                             lengthArguments[1].Value is int maximumLength)
                    {
                        minLength = minimumLength;
                        maxLength = maximumLength;
                        isLengthRange = true;
                    }

                    break;
                }

                case SdpAttributeNames.SingleColumnCollection:
                {
                    hasSingleColumnCollectionAttribute = true;
                    if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].IsNull)
                    {
                        nullArgumentAttribute ??= nameof(SdpAttributeNames.SingleColumnCollection);
                    }

                    if (attr.ConstructorArguments.Length > 0 &&
                        attr.ConstructorArguments[0].Value is string separator)
                    {
                        singleColumnSeparator = separator;
                    }
                    else
                    {
                        singleColumnSeparator = DefaultSingleColumnSeparator;
                    }

                    break;
                }

                case SdpAttributeNames.ForeignKey:
                case SdpAttributeNames.SwitchForeignKey:
                {
                    isForeignKey = true;
                    break;
                }

                case SdpAttributeNames.Ignore:
                {
                    isIgnored = true;
                    break;
                }

                case SdpAttributeNames.GreaterThan:
                case SdpAttributeNames.GreaterThanOrEqual:
                case SdpAttributeNames.LessThan:
                case SdpAttributeNames.LessThanOrEqual:
                {
                    if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].IsNull)
                    {
                        nullArgumentAttribute ??= ColumnComparisonNames.ShortName(attrClass.Name);
                    }

                    if (attr.ConstructorArguments.Length > 0 &&
                        attr.ConstructorArguments[0].Value is string otherParameterName)
                    {
                        var comparisonKind = ColumnComparisonNames.KindOf(attrClass.Name);
                        comparisons.Add(new ColumnComparisonInfo(comparisonKind, otherParameterName));
                    }

                    break;
                }

                default:
                {
                    hasUnsupportedAttribute = true;
                    break;
                }
            }
        }

        if (isIgnored)
        {
            return ParameterAnalysis.Ignored(param.Name, columnName, param.Type);
        }

        var kind = TypeClassifier.ClassifyScalar(param.Type);
        var isNullable = TypeClassifier.IsNullable(param.Type);

        CollectionInfo? collection = null;
        var classified = TypeClassifier.ClassifyCollection(param.Type);
        if (classified is not null)
        {
            var collectionKind = classified.Kind;
            if (singleColumnSeparator is not null)
            {
                collectionKind = collectionKind switch
                {
                    CollectionKind.ImmutableArray => CollectionKind.SingleColumnImmutableArray,
                    CollectionKind.FrozenSet => CollectionKind.SingleColumnFrozenSet,
                    _ => collectionKind,
                };
            }

            var isMultiColumnArrayOrSet = collectionKind is CollectionKind.ImmutableArray or CollectionKind.FrozenSet;
            var elementIsNonScalar = classified.ElementKind is ScalarKind.Unsupported;

            NestedRecordInfo? valueNested = null;
            NestedRecordInfo? elementNested = null;
            if (collectionKind == CollectionKind.FrozenDictionary)
            {
                valueNested = AnalyzeNestedRecord(classified.ElementType, visiting, cancellationToken);
            }
            else if (elementIsNonScalar)
            {
                // 한 셀에 이어 적는 컬렉션은 조각 하나가 원소 하나라서 레코드 가운데 강타입 래퍼만 원소로 받는다.
                var analyzedElement = AnalyzeNestedRecord(classified.ElementType, visiting, cancellationToken);
                if (isMultiColumnArrayOrSet || analyzedElement is { IsTypeBrandingRecord: true })
                {
                    elementNested = analyzedElement;
                }
            }

            var hasFixedColumnCount = singleColumnSeparator is null && !isLengthRange && maxLength > 0;

            collection = classified with
            {
                Kind = collectionKind,
                Length = hasFixedColumnCount ? maxLength!.Value : 0,
                Separator = singleColumnSeparator,
                MinLength = minLength,
                MaxLength = maxLength,
                IsLengthRange = isLengthRange,
                ValueNested = valueNested,
                ElementNested = elementNested,
            };
        }

        NestedRecordInfo? nested = null;
        if (kind == ScalarKind.Unsupported && collection is null)
        {
            nested = AnalyzeNestedRecord(param.Type, visiting, cancellationToken);
        }

        return new ParameterAnalysis(
            param.Name,
            columnName,
            param.Type,
            kind,
            isNullable,
            isKey,
            nullString,
            dateTimeFormat,
            timeSpanFormat,
            range,
            regexPattern,
            nested,
            collection,
            hasUnsupportedAttribute,
            hasLengthAttribute,
            hasSingleColumnCollectionAttribute,
            isIgnored,
            comparisons.ToImmutable(),
            nullArgumentAttribute,
            isForeignKey);
    }

    private static NestedRecordInfo? AnalyzeNestedRecord(
        ITypeSymbol type,
        HashSet<INamedTypeSymbol> visiting,
        CancellationToken cancellationToken)
    {
        var underlying = TypeClassifier.UnwrapNullable(type);
        if (underlying is not INamedTypeSymbol named)
        {
            return null;
        }

        if (!named.IsRecord)
        {
            return null;
        }

        if (!visiting.Add(named))
        {
            return null;
        }

        var primaryCtor = SymbolResolver.FindPrimaryConstructor(named);
        if (primaryCtor is null)
        {
            visiting.Remove(named);

            return null;
        }

        var parameters = AnalyzeParameters(primaryCtor, visiting, cancellationToken);

        visiting.Remove(named);

        var nested = new NestedRecordInfo(named, parameters);
        if (!nested.IsTypeBrandingRecord)
        {
            return nested;
        }

        var brandingValue = parameters[0] with { IsBrandingValue = true };

        return nested with { Parameters = ImmutableArray.Create(brandingValue) };
    }

    private static RangeInfo? ExtractRangeInfo(AttributeData attr)
    {
        var arguments = attr.ConstructorArguments;
        if (arguments.Length == 2)
        {
            if (arguments[0].Type?.SpecialType == SpecialType.System_String)
            {
                return new RangeInfo(Minimum: arguments[0].Value, Maximum: arguments[1].Value, RangeArgKind.String);
            }

            return new RangeInfo(Minimum: arguments[0].Value, Maximum: arguments[1].Value, RangeArgKind.Numeric);
        }

        return null;
    }
}
