using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal sealed record FkTargetResolution(
    string? TargetUnwrapMember,
    bool CastsTargetEnumToValueType,
    INamedTypeSymbol? TargetEnumParsedFromString,
    bool IsTargetKey,
    bool IsTargetNullable,
    bool TargetValueMayBeNull);

internal sealed record FkTargetConversion(
    IParameterSymbol? BrandingValue,
    bool CastsEnumToValueType,
    INamedTypeSymbol? EnumParsedFromString);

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

    public static bool IsKeyParameter(IParameterSymbol parameter)
    {
        return parameter.GetAttributes()
            .Where(SdpAttributeNames.IsSdpAttribute)
            .Any(static attribute => attribute.AttributeClass!.Name == SdpAttributeNames.Key);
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
        var directConversion = ResolveValueConversion(unwrappedFk, unwrappedTarget, brandingValue: null);
        if (directConversion is not null)
        {
            return directConversion;
        }

        var brandingValue = FindBrandingValueParameter(unwrappedTarget);
        if (brandingValue is null)
        {
            return null;
        }

        var unwrappedBrandingValue = TypeClassifier.UnwrapNullable(brandingValue.Type);

        return ResolveValueConversion(unwrappedFk, unwrappedBrandingValue, brandingValue);
    }

    private static FkTargetConversion? ResolveValueConversion(
        ITypeSymbol unwrappedFk,
        ITypeSymbol unwrappedValue,
        IParameterSymbol? brandingValue)
    {
        if (SymbolEqualityComparer.Default.Equals(unwrappedFk, unwrappedValue))
        {
            return new FkTargetConversion(brandingValue, CastsEnumToValueType: false, EnumParsedFromString: null);
        }

        if (IsEnumWithUnderlyingType(unwrappedValue, unwrappedFk))
        {
            return new FkTargetConversion(brandingValue, CastsEnumToValueType: true, EnumParsedFromString: null);
        }

        var enumFromString = FindEnumParsedFromString(unwrappedValue, unwrappedFk);
        if (enumFromString is null)
        {
            return null;
        }

        return new FkTargetConversion(brandingValue, CastsEnumToValueType: false, enumFromString);
    }

    private static INamedTypeSymbol? FindEnumParsedFromString(ITypeSymbol type, ITypeSymbol fkType)
    {
        if (fkType.SpecialType != SpecialType.System_String)
        {
            return null;
        }

        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
        {
            return null;
        }

        return enumType;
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
        string columnName,
        bool allowsNullableTarget)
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
        if (!isNullabilityCompatible && !allowsNullableTarget)
        {
            return null;
        }

        var isTargetNullable = TypeClassifier.IsNullable(targetParam.Type);
        var isBrandingValueNullable = conversion.BrandingValue is not null &&
                                      TypeClassifier.IsNullable(conversion.BrandingValue.Type);

        return new FkTargetResolution(
            conversion.BrandingValue?.Name,
            conversion.CastsEnumToValueType,
            conversion.EnumParsedFromString,
            IsKeyParameter(targetParam),
            isTargetNullable,
            TargetValueMayBeNull: isTargetNullable || isBrandingValueNullable);
    }
}
