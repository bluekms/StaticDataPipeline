using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal sealed record FkTargetResolution(
    string? TargetUnwrapMember,
    bool CastsTargetEnumToValueType,
    bool IsTargetNullable);

internal sealed record FkTargetConversion(IParameterSymbol? BrandingValue, bool CastsEnumToValueType);

internal sealed record FkValueShape(ITypeSymbol ValueType, FkCollectionKind Collection, string? ValueDisplayMember);

internal static class FkTargetResolver
{
    public static ITypeSymbol ResolveFkValueType(ITypeSymbol parameterType)
    {
        var collection = TypeClassifier.ClassifyCollection(TypeClassifier.UnwrapNullable(parameterType));
        if (collection is null || collection.Kind == CollectionKind.FrozenDictionary)
        {
            return parameterType;
        }

        if (collection.ElementKind == ScalarKind.Unsupported)
        {
            var unwrappedElementType = TypeClassifier.UnwrapNullable(collection.ElementType);
            var elementBrandingValue = FindBrandingValueParameter(unwrappedElementType);
            if (elementBrandingValue is null)
            {
                return parameterType;
            }
        }

        return collection.ElementType;
    }

    public static FkValueShape ResolveValueShape(ITypeSymbol parameterType)
    {
        var valueType = ResolveFkValueType(parameterType);
        var collection = ResolveCollectionKind(parameterType, valueType);
        var valueDisplayMember = ResolveValueDisplayMember(valueType);

        return new FkValueShape(valueType, collection, valueDisplayMember);
    }

    // ResolveFkValueType 이 파라미터 타입을 그대로 돌려줬다면 컬렉션으로 다루지 않는 자리다.
    private static FkCollectionKind ResolveCollectionKind(ITypeSymbol parameterType, ITypeSymbol valueType)
    {
        if (SymbolEqualityComparer.Default.Equals(valueType, parameterType))
        {
            return FkCollectionKind.None;
        }

        var collection = TypeClassifier.ClassifyCollection(TypeClassifier.UnwrapNullable(parameterType));

        return collection is { Kind: CollectionKind.FrozenSet }
            ? FkCollectionKind.Set
            : FkCollectionKind.Array;
    }

    public static string? ResolveValueDisplayMember(ITypeSymbol valueType)
    {
        var brandingValue = FindBrandingValueParameter(TypeClassifier.UnwrapNullable(valueType));

        return brandingValue?.Name;
    }

    private static IParameterSymbol? FindTargetParameter(
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        string tableSetParameter,
        string columnName)
    {
        if (!recordsByTableSetParameter.TryGetValue(tableSetParameter, out var targetRecord) || targetRecord is null)
        {
            return null;
        }

        var primaryCtor = SymbolResolver.FindPrimaryConstructor(targetRecord);
        if (primaryCtor is null)
        {
            return null;
        }

        return primaryCtor.Parameters
            .FirstOrDefault(param => param.Name == columnName);
    }

    private static IParameterSymbol? FindBrandingValueParameter(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol namedType)
        {
            return null;
        }

        var primaryCtor = SymbolResolver.FindPrimaryConstructor(namedType);
        if (primaryCtor is null || primaryCtor.Parameters.Length != 1)
        {
            return null;
        }

        var valueParam = primaryCtor.Parameters[0];
        var valueType = TypeClassifier.UnwrapNullable(valueParam.Type);
        var valueCollection = TypeClassifier.ClassifyCollection(valueType);
        if (valueCollection is not null)
        {
            return null;
        }

        var valueKind = TypeClassifier.ClassifyScalar(valueType);
        if (valueKind == ScalarKind.Unsupported)
        {
            return null;
        }

        return valueParam;
    }

    public static FkTargetConversion? ResolveTargetConversion(ITypeSymbol fkValueType, ITypeSymbol targetType)
    {
        var unwrappedFk = TypeClassifier.UnwrapNullable(fkValueType);
        var unwrappedTarget = TypeClassifier.UnwrapNullable(targetType);
        if (SymbolEqualityComparer.Default.Equals(unwrappedFk, unwrappedTarget))
        {
            return new FkTargetConversion(BrandingValue: null, CastsEnumToValueType: false);
        }

        if (IsEnumWithUnderlyingType(unwrappedTarget, unwrappedFk))
        {
            return new FkTargetConversion(BrandingValue: null, CastsEnumToValueType: true);
        }

        var brandingValue = FindBrandingValueParameter(unwrappedTarget);
        if (brandingValue is null)
        {
            return null;
        }

        var unwrappedBrandingValue = TypeClassifier.UnwrapNullable(brandingValue.Type);
        if (SymbolEqualityComparer.Default.Equals(unwrappedFk, unwrappedBrandingValue))
        {
            return new FkTargetConversion(brandingValue, CastsEnumToValueType: false);
        }

        if (IsEnumWithUnderlyingType(unwrappedBrandingValue, unwrappedFk))
        {
            return new FkTargetConversion(brandingValue, CastsEnumToValueType: true);
        }

        return null;
    }

    private static bool IsEnumWithUnderlyingType(ITypeSymbol type, ITypeSymbol underlyingType)
    {
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
        {
            return false;
        }

        return SymbolEqualityComparer.Default.Equals(enumType.EnumUnderlyingType, underlyingType);
    }

    public static bool IsNullabilityCompatible(
        ITypeSymbol fkValueType,
        ITypeSymbol targetType,
        IParameterSymbol? brandingValue)
    {
        if (TypeClassifier.IsNullable(fkValueType))
        {
            return true;
        }

        if (TypeClassifier.IsNullable(targetType))
        {
            return false;
        }

        return brandingValue is null || !TypeClassifier.IsNullable(brandingValue.Type);
    }

    public static FkTargetResolution? ResolveFkTarget(
        ITypeSymbol parameterType,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        string tableSetParameter,
        string columnName)
    {
        var targetParam = FindTargetParameter(recordsByTableSetParameter, tableSetParameter, columnName);
        if (targetParam is null)
        {
            return null;
        }

        var unwrappedTarget = TypeClassifier.UnwrapNullable(targetParam.Type);
        var targetCollection = TypeClassifier.ClassifyCollection(unwrappedTarget);
        if (targetCollection is not null)
        {
            return null;
        }

        var valueType = ResolveFkValueType(parameterType);
        var conversion = ResolveTargetConversion(valueType, targetParam.Type);
        if (conversion is null)
        {
            return null;
        }

        var isNullabilityCompatible = IsNullabilityCompatible(valueType, targetParam.Type, conversion.BrandingValue);
        if (!isNullabilityCompatible)
        {
            return null;
        }

        var isTargetNullable = TypeClassifier.IsNullable(targetParam.Type);

        return new FkTargetResolution(conversion.BrandingValue?.Name, conversion.CastsEnumToValueType, isTargetNullable);
    }
}
