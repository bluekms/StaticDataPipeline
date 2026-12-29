using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sdp.SourceGenerator.Generators;

internal static class CollectionParameterValidator
{
    public static HashSet<string> ValidateCollectionParameterUsage(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        List<QualifiedParameter> allParameters,
        List<Diagnostic> diagnostics)
    {
        var rejected = new HashSet<string>();

        foreach (var qualified in allParameters)
        {
            var param = qualified.Parameter;
            if (IsNullableCollection(param.Type))
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.NullableCollectionNotSupported,
                    SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                    symbol.ToDisplayString(),
                    qualified.Path));
                rejected.Add(qualified.Path);
                continue;
            }

            if (param is { HasSingleColumnCollectionAttribute: true, Collection.Kind: CollectionKind.FrozenDictionary })
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.SingleColumnCollectionNotAllowedOnDictionary,
                    SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                    symbol.ToDisplayString(),
                    qualified.Path));
                rejected.Add(qualified.Path);
            }
        }

        return rejected;
    }

    private static bool IsNullableCollection(ITypeSymbol type)
    {
        if (!TypeClassifier.IsNullable(type))
        {
            return false;
        }

        var collectionType = TypeClassifier.UnwrapNullable(type);

        return TypeClassifier.ClassifyCollection(collectionType) is not null;
    }

    public static HashSet<string> ValidateLengthValue(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        List<QualifiedParameter> allParameters,
        List<Diagnostic> diagnostics)
    {
        var rejected = new HashSet<string>();

        foreach (var qualified in allParameters)
        {
            var param = qualified.Parameter;
            if (param.Collection is not { MinLength: { } minLength, MaxLength: { } maxLength } collection)
            {
                continue;
            }

            if (maxLength < 1)
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.LengthMustBePositive,
                    SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                    symbol.ToDisplayString(),
                    qualified.Path,
                    maxLength));
                rejected.Add(qualified.Path);
            }
            else if (minLength < 0)
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.LengthMinimumMustBeNonNegative,
                    SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                    symbol.ToDisplayString(),
                    qualified.Path,
                    minLength));
                rejected.Add(qualified.Path);
            }
            else if (minLength > maxLength)
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.RangeMinimumExceedsMaximum,
                    SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                    symbol.ToDisplayString(),
                    qualified.Path,
                    minLength,
                    maxLength));
                rejected.Add(qualified.Path);
            }
            else if (collection.IsLengthRange && minLength == maxLength)
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.LengthRangeBoundsMustDiffer,
                    SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                    symbol.ToDisplayString(),
                    qualified.Path,
                    maxLength));
                rejected.Add(qualified.Path);
            }
        }

        return rejected;
    }

    public static HashSet<string> ValidateFrozenDictionaryKeys(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        List<QualifiedParameter> allParameters,
        List<Diagnostic> diagnostics)
    {
        var rejected = new HashSet<string>();

        foreach (var qualified in allParameters)
        {
            var param = qualified.Parameter;
            if (param.Collection is not { Kind: CollectionKind.FrozenDictionary, ValueNested: { } valueNested } info)
            {
                continue;
            }

            if (valueNested.Parameters.All(static nestedParameter => nestedParameter.IsIgnored))
            {
                continue;
            }

            var keyParams = valueNested.Parameters.Where(static nestedParameter => nestedParameter.IsKey).ToList();
            if (keyParams.Count != 1)
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.FrozenDictionaryValueMustHaveSingleKey,
                    SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                    symbol.ToDisplayString(),
                    qualified.Path,
                    valueNested.Symbol.ToDisplayString(),
                    keyParams.Count));
                rejected.Add(qualified.Path);
                continue;
            }

            var keyParam = keyParams[0];

            // nullable [Key] 는 ValidateKeyNullability 가 SDP0022 로 알린다.
            // ? 만 지우면 Dictionary 의 키 타입과 같아지는 경우에는 SDP0018 을 겹쳐 내지 않는다.
            var keyTypeWithoutNullable = TypeClassifier.UnwrapNullable(keyParam.Type);
            var isSameTypeWithoutNullable = SymbolEqualityComparer.Default.Equals(keyTypeWithoutNullable, info.KeyType);
            if (keyParam.IsNullable && isSameTypeWithoutNullable)
            {
                continue;
            }

            if (!ParameterEmittability.IsFrozenDictionaryKeyCompatible(info, keyParam))
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.FrozenDictionaryKeyTypeMismatch,
                    SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                    symbol.ToDisplayString(),
                    qualified.Path,
                    info.KeyType!.ToDisplayString(),
                    valueNested.Symbol.ToDisplayString(),
                    keyParam.Name,
                    keyParam.Type.ToDisplayString()));
                rejected.Add(qualified.Path);
            }
        }

        return rejected;
    }
}
