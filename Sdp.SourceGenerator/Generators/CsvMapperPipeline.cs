using System.Collections.Immutable;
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

        KeyParameterValidator.ValidateKeyUniqueness(symbol, syntax, parameters, diagnostics);
        KeyParameterValidator.WarnKeyOnIgnoredParameters(symbol, primaryCtor, diagnostics);

        var rangeValidator = new RangeAttributeValidator(symbol, syntax, allParameters, diagnostics);

        var specificallyRejected = CollectionParameterValidator.ValidateCollectionParameterUsage(symbol, syntax, allParameters, diagnostics);
        specificallyRejected.UnionWith(rangeValidator.ValidateRedundantStringRange());

        specificallyRejected.UnionWith(rangeValidator.ValidateNumericRangeBounds());

        specificallyRejected.UnionWith(rangeValidator.ValidateStringRangeBounds());

        specificallyRejected.UnionWith(
            new AttributeApplicabilityValidator(symbol, syntax, allParameters, diagnostics).Validate());

        var rejectedLengths = CollectionParameterValidator.ValidateLengthValue(symbol, syntax, allParameters, diagnostics);
        specificallyRejected.UnionWith(rejectedLengths);

        specificallyRejected.UnionWith(rangeValidator.ValidateRangeOrdering());

        var rejectedNestedRecords = NestedRecordParameterValidator.ValidateNestedRecordParameters(symbol, syntax, allParameters, diagnostics);
        specificallyRejected.UnionWith(rejectedNestedRecords);

        var rejectedDictionaryKeys = CollectionParameterValidator.ValidateFrozenDictionaryKeys(symbol, syntax, allParameters, diagnostics);
        specificallyRejected.UnionWith(rejectedDictionaryKeys);

        var rejectedSingleValueRecords = NestedRecordParameterValidator.ValidateSingleValueRecordInnerValues(symbol, syntax, allParameters, diagnostics);
        specificallyRejected.UnionWith(rejectedSingleValueRecords);

        var rejectedNullableKeys = KeyParameterValidator.ValidateKeyNullability(symbol, syntax, allParameters, diagnostics);
        specificallyRejected.UnionWith(rejectedNullableKeys);
        KeyParameterValidator.ValidateKeyEnumValues(symbol, syntax, allParameters, diagnostics);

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
}
