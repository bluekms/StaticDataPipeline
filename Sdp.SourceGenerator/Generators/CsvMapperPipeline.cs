using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sdp.SourceGenerator.Generators;

internal static class CsvMapperPipeline
{
    public static void Register(IncrementalGeneratorInitializationContext context)
    {
        var analyses = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                SdpAttributeNames.StaticDataRecordMetadataName,
                predicate: static (node, _) => node is RecordDeclarationSyntax,
                transform: static (syntaxContext, cancellationToken) => Analyze(syntaxContext, cancellationToken));
        context.RegisterSourceOutput(analyses, static (sourceProductionContext, analysis) =>
        {
            foreach (var diagnostic in analysis.Diagnostics)
            {
                sourceProductionContext.ReportDiagnostic(diagnostic);
            }

            if (analysis is not RecordAnalysis.Mapper mapper)
            {
                return;
            }

            var source = CsvMapperEmitter.Emit(mapper);
            sourceProductionContext.AddSource(mapper.HintName, source);
        });
    }

    private static RecordAnalysis Analyze(
        GeneratorAttributeSyntaxContext attributeContext,
        CancellationToken cancellationToken)
    {
        var diagnostics = new List<Diagnostic>();

        var symbol = (INamedTypeSymbol)attributeContext.TargetSymbol;
        var syntax = (RecordDeclarationSyntax)attributeContext.TargetNode;

        if (SymbolResolver.IsGenericOrNestedInGeneric(symbol))
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.RecordCannotBeGeneric,
                syntax.Identifier.GetLocation(),
                symbol.ToDisplayString()));

            return new RecordAnalysis.DiagnosticsOnly(symbol, diagnostics);
        }

        var isRecordPartial = syntax.Modifiers.Any(static m => m.IsKind(SyntaxKind.PartialKeyword));
        if (!isRecordPartial)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.RecordMustBePartial,
                syntax.Identifier.GetLocation(),
                symbol.ToDisplayString()));
        }

        if (!symbol.IsSealed)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.RecordMustBeSealed,
                syntax.Identifier.GetLocation(),
                symbol.ToDisplayString()));
        }

        var allContainingPartial = SymbolResolver.AreContainingTypesPartial(symbol, diagnostics);

        var primaryCtor = SymbolResolver.FindPrimaryConstructor(symbol);
        if (primaryCtor is null)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.RecordMustHaveSinglePrimaryConstructor,
                syntax.Identifier.GetLocation(),
                symbol.ToDisplayString()));

            return new RecordAnalysis.DiagnosticsOnly(symbol, diagnostics);
        }

        var parameters = ParameterAnalyzer.CollectParameters(
            primaryCtor,
            cancellationToken);
        var allParameters = FlattenParameters(parameters);

        ValidateKeyUniqueness(symbol, syntax, parameters, diagnostics);
        WarnKeyOnIgnoredParameters(symbol, primaryCtor, diagnostics);

        var rangeValidator = new RangeAttributeValidator(symbol, syntax, allParameters, diagnostics);

        var specificallyRejected = ValidateCollectionParameterUsage(symbol, syntax, allParameters, diagnostics);
        specificallyRejected.UnionWith(rangeValidator.ValidateRedundantStringRange());

        specificallyRejected.UnionWith(rangeValidator.ValidateNumericRangeBounds());

        specificallyRejected.UnionWith(rangeValidator.ValidateStringRangeBounds());

        specificallyRejected.UnionWith(
            new AttributeApplicabilityValidator(symbol, syntax, allParameters, diagnostics).Validate());

        specificallyRejected.UnionWith(ValidateLengthValue(symbol, syntax, allParameters, diagnostics));

        specificallyRejected.UnionWith(rangeValidator.ValidateRangeOrdering());

        specificallyRejected.UnionWith(ValidateNestedRecordParameters(symbol, syntax, allParameters, diagnostics));

        specificallyRejected.UnionWith(ValidateFrozenDictionaryKeys(symbol, syntax, allParameters, diagnostics));

        var rejectedSingleValueRecords = ValidateSingleValueRecordInnerValues(symbol, syntax, allParameters, diagnostics);
        specificallyRejected.UnionWith(rejectedSingleValueRecords);

        specificallyRejected.UnionWith(ValidateKeyNullability(symbol, syntax, allParameters, diagnostics));
        ValidateKeyEnumValues(symbol, syntax, allParameters, diagnostics);

        var comparisonValidator = new ColumnComparisonValidator(symbol, syntax, parameters, diagnostics);
        specificallyRejected.UnionWith(comparisonValidator.Validate());

        var interval = IntervalAnalyzer.Analyze(symbol, syntax, parameters, diagnostics);

        var unsupportedParameterNames = parameters
            .Where(static param => !ParameterEmittability.IsParameterEmittable(param))
            .Where(param => !specificallyRejected.Contains(param.Name))
            .Where(param => !specificallyRejected.Any(
                path => path.StartsWith(param.Name + ".", StringComparison.Ordinal)))
            .Select(static param => "'" + param.Name + "' (" + param.Type.ToDisplayString() + ")")
            .ToList();
        if (unsupportedParameterNames.Count > 0)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.UnsupportedMapperParameter,
                syntax.Identifier.GetLocation(),
                symbol.ToDisplayString(),
                string.Join(", ", unsupportedParameterNames)));
        }

        var canEmitMapperShell = isRecordPartial && allContainingPartial;
        if (!canEmitMapperShell)
        {
            return new RecordAnalysis.DiagnosticsOnly(symbol, diagnostics);
        }

        var hasUnsupportedParameter = specificallyRejected.Count > 0 || unsupportedParameterNames.Count > 0;
        if (hasUnsupportedParameter)
        {
            return new RecordAnalysis.NotSupportedMapper(symbol, diagnostics);
        }

        return new RecordAnalysis.CsvMapper(symbol, diagnostics, parameters, interval);
    }

    private static List<QualifiedParameter> FlattenParameters(ImmutableArray<ParameterAnalysis> parameters)
    {
        var result = new List<QualifiedParameter>();
        var visitedNestedRecords = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        AddParameters(parameters, pathPrefix: string.Empty, visitedNestedRecords, result);

        return result;
    }

    private static void AddParameters(
        ImmutableArray<ParameterAnalysis> parameters,
        string pathPrefix,
        HashSet<INamedTypeSymbol> visitedNestedRecords,
        List<QualifiedParameter> result)
    {
        foreach (var param in parameters)
        {
            if (param.IsIgnored)
            {
                continue;
            }

            var path = pathPrefix.Length == 0 ? param.Name : pathPrefix + "." + param.Name;
            result.Add(new QualifiedParameter(path, param));

            if (param.Nested is { } nested && visitedNestedRecords.Add(nested.Symbol))
            {
                AddParameters(nested.Parameters, path, visitedNestedRecords, result);
            }

            if (param.Collection is not null)
            {
                if (param.Collection.ElementNested is { } elementNested && visitedNestedRecords.Add(elementNested.Symbol))
                {
                    AddParameters(elementNested.Parameters, path, visitedNestedRecords, result);
                }

                if (param.Collection.ValueNested is { } valueNested && visitedNestedRecords.Add(valueNested.Symbol))
                {
                    AddParameters(valueNested.Parameters, path, visitedNestedRecords, result);
                }
            }
        }
    }

    private static void ValidateKeyUniqueness(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        ImmutableArray<ParameterAnalysis> parameters,
        List<Diagnostic> diagnostics)
    {
        var keyNames = parameters
            .Where(static param => param.IsKey)
            .Select(static param => param.Name)
            .ToList();
        if (keyNames.Count > 1)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.MultipleKeyAttributes,
                SymbolResolver.FindParameterLocation(symbol, syntax, keyNames[1]),
                symbol.ToDisplayString(),
                keyNames.Count,
                string.Join(", ", keyNames)));
        }
    }

    private static void WarnKeyOnIgnoredParameters(
        INamedTypeSymbol symbol,
        IMethodSymbol primaryCtor,
        List<Diagnostic> diagnostics)
    {
        foreach (var param in primaryCtor.Parameters)
        {
            var attributeNames = param.GetAttributes()
                .Where(static attr => SdpAttributeNames.IsSdpAttribute(attr))
                .Select(static attr => attr.AttributeClass!.Name)
                .ToList();
            var isKey = attributeNames.Contains(SdpAttributeNames.Key);
            var isIgnored = attributeNames.Contains(SdpAttributeNames.Ignore);
            if (!isKey || !isIgnored)
            {
                continue;
            }

            var location = param.Locations.FirstOrDefault() ?? Location.None;
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.KeyOnIgnoredParameter,
                location,
                symbol.ToDisplayString(),
                param.Name));
        }
    }

    private static HashSet<string> ValidateCollectionParameterUsage(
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

    private static HashSet<string> ValidateLengthValue(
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

    private static HashSet<string> ValidateKeyNullability(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        List<QualifiedParameter> allParameters,
        List<Diagnostic> diagnostics)
    {
        var rejected = new HashSet<string>();

        foreach (var qualified in allParameters)
        {
            var param = qualified.Parameter;
            if (!param.IsKey || !param.IsNullable)
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.KeyMustBeNonNullable,
                SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                symbol.ToDisplayString(),
                qualified.Path));
            rejected.Add(qualified.Path);
        }

        return rejected;
    }

    private static void ValidateKeyEnumValues(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        List<QualifiedParameter> allParameters,
        List<Diagnostic> diagnostics)
    {
        foreach (var qualified in allParameters)
        {
            var param = qualified.Parameter;
            if (!param.IsKey)
            {
                continue;
            }

            var valueType = param.Nested is { IsTypeBrandingRecord: true } wrapper
                ? wrapper.Parameters[0].Type
                : param.Type;
            var member = SymbolResolver.FindEnumMemberWithoutValue(valueType);
            if (member is null)
            {
                continue;
            }

            var location = SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path);
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.KeyEnumMemberWithoutValue,
                location,
                symbol.ToDisplayString(),
                qualified.Path,
                member.ContainingType.ToDisplayString(),
                member.Name,
                Convert.ToString(member.ConstantValue, CultureInfo.InvariantCulture)));
        }
    }

    private static HashSet<string> ValidateSingleValueRecordInnerValues(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        List<QualifiedParameter> allParameters,
        List<Diagnostic> diagnostics)
    {
        var rejected = new HashSet<string>();

        foreach (var qualified in allParameters)
        {
            var param = qualified.Parameter;
            var singleValueRecord = param.Nested ?? param.Collection?.ElementNested;
            if (singleValueRecord is not { IsTypeBrandingRecord: true })
            {
                continue;
            }

            var innerValue = singleValueRecord.Parameters[0];
            if (!innerValue.IsNullable)
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SingleValueRecordInnerMustBeNonNullable,
                SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                symbol.ToDisplayString(),
                qualified.Path,
                EmitHelper.DisplayNameWithoutNullable(singleValueRecord.Symbol),
                innerValue.Name));
            rejected.Add(qualified.Path);
        }

        return rejected;
    }

    // 스캐너의 RecordTypeChecker.CheckHasParameters 와 같은 기준이어야 한다. [Ignore] 파라미터는 세지 않는다.
    private static HashSet<string> ValidateNestedRecordParameters(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        List<QualifiedParameter> allParameters,
        List<Diagnostic> diagnostics)
    {
        var rejected = new HashSet<string>();

        foreach (var qualified in allParameters)
        {
            var param = qualified.Parameter;
            var nested = param.Nested ?? param.Collection?.ElementNested ?? param.Collection?.ValueNested;
            var recordWithoutParameters = FindRecordWithoutPrimaryConstructor(param.EffectiveType);
            if (nested is not null && nested.Parameters.All(static nestedParameter => nestedParameter.IsIgnored))
            {
                recordWithoutParameters = nested.Symbol;
            }

            if (recordWithoutParameters is null)
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.RecordParameterTypeHasNoParameters,
                SymbolResolver.FindParameterLocation(symbol, syntax, qualified.Path),
                symbol.ToDisplayString(),
                qualified.Path,
                EmitHelper.DisplayNameWithoutNullable(recordWithoutParameters)));
            rejected.Add(qualified.Path);
        }

        return rejected;
    }

    // record Slot; 처럼 괄호 없이 선언한 레코드는 기본 생성자가 없어 중첩 레코드로 분석되지 않는다.
    // 생성자는 구문으로 찾으므로 이 프로젝트에 선언한 레코드만 본다. 참조한 어셈블리의 레코드는 구문이 없다.
    private static INamedTypeSymbol? FindRecordWithoutPrimaryConstructor(ITypeSymbol type)
    {
        var unwrapped = TypeClassifier.UnwrapNullable(type);
        if (unwrapped is not INamedTypeSymbol { IsRecord: true } record)
        {
            return null;
        }

        if (record.DeclaringSyntaxReferences.Length == 0)
        {
            return null;
        }

        var primaryConstructor = SymbolResolver.FindPrimaryConstructor(record);
        if (primaryConstructor is not null)
        {
            return null;
        }

        return record;
    }

    private static HashSet<string> ValidateFrozenDictionaryKeys(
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
