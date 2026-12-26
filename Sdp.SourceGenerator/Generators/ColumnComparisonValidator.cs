using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sdp.SourceGenerator.Generators;

internal sealed class ColumnComparisonValidator(
    INamedTypeSymbol symbol,
    RecordDeclarationSyntax syntax,
    ImmutableArray<ParameterAnalysis> parameters,
    List<Diagnostic> diagnostics)
{
    private readonly HashSet<string> rejected = new();
    private readonly HashSet<INamedTypeSymbol> visitedNestedRecords = new(SymbolEqualityComparer.Default);

    public HashSet<string> Validate()
    {
        ValidateSiblings(parameters, pathPrefix: string.Empty);

        return rejected;
    }

    private void ValidateSiblings(ImmutableArray<ParameterAnalysis> siblings, string pathPrefix)
    {
        foreach (var param in siblings)
        {
            if (param.IsIgnored)
            {
                continue;
            }

            var path = PathOf(pathPrefix, param.Name);

            foreach (var comparison in param.Comparisons)
            {
                ValidateComparison(param, comparison, siblings, path);
            }

            ValidateNested(param.Nested, path);
            ValidateNested(param.Collection?.ElementNested, path);
            ValidateNested(param.Collection?.ValueNested, path);
        }

        ReportComparisonsDeclaredOnBothColumns(siblings, pathPrefix);
    }

    private void ReportComparisonsDeclaredOnBothColumns(ImmutableArray<ParameterAnalysis> siblings, string pathPrefix)
    {
        for (var i = 0; i < siblings.Length; i++)
        {
            var param = siblings[i];
            if (param.IsIgnored)
            {
                continue;
            }

            foreach (var comparison in param.Comparisons)
            {
                var earlier = siblings
                    .Take(i)
                    .FirstOrDefault(x => x.Name == comparison.OtherParameterName);
                if (earlier is null)
                {
                    continue;
                }

                var mirrorKind = ColumnComparisonNames.MirrorOf(comparison.Kind);
                var isDeclaredOnEarlier = earlier.Comparisons
                    .Where(x => x.Kind == mirrorKind)
                    .Any(x => x.OtherParameterName == param.Name);
                if (!isDeclaredOnEarlier)
                {
                    continue;
                }

                var path = PathOf(pathPrefix, param.Name);
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.ComparisonDeclaredOnBothColumns,
                    SymbolResolver.FindParameterLocation(symbol, syntax, path),
                    symbol.ToDisplayString(),
                    path,
                    comparison.Kind.ToString(),
                    earlier.Name,
                    mirrorKind.ToString()));
            }
        }
    }

    private static string PathOf(string pathPrefix, string parameterName)
    {
        return pathPrefix.Length == 0 ? parameterName : pathPrefix + "." + parameterName;
    }

    private void ValidateNested(NestedRecordInfo? nested, string path)
    {
        if (nested is null)
        {
            return;
        }

        if (!visitedNestedRecords.Add(nested.Symbol))
        {
            return;
        }

        ValidateSiblings(nested.Parameters, path);
    }

    private void ValidateComparison(
        ParameterAnalysis param,
        ColumnComparisonInfo comparison,
        ImmutableArray<ParameterAnalysis> siblings,
        string path)
    {
        var attributeName = comparison.Kind.ToString();

        var isSingleValue = param.Collection is null && param.Nested is null;
        var isApplicable = isSingleValue && ColumnComparisonNames.IsComparableKind(param.Kind);
        if (!isApplicable)
        {
            Report(SdpDiagnostics.AttributeNotApplicable, path, attributeName, param.Type.ToDisplayString());

            return;
        }

        if (comparison.OtherParameterName == param.Name)
        {
            Report(SdpDiagnostics.ComparisonColumnIsSelf, path, attributeName);

            return;
        }

        var other = siblings.FirstOrDefault(x => x.Name == comparison.OtherParameterName);
        if (other is null)
        {
            Report(SdpDiagnostics.ComparisonColumnNotFound, path, attributeName, comparison.OtherParameterName);

            return;
        }

        if (other.IsIgnored || other.Collection is not null)
        {
            Report(SdpDiagnostics.ComparisonColumnNotComparable, path, attributeName, other.Name);

            return;
        }

        var paramType = TypeClassifier.UnwrapNullable(param.Type);
        var otherType = TypeClassifier.UnwrapNullable(other.Type);
        if (!SymbolEqualityComparer.Default.Equals(paramType, otherType))
        {
            Report(
                SdpDiagnostics.ComparisonColumnTypeMismatch,
                path,
                attributeName,
                other.Name,
                otherType.ToDisplayString(),
                paramType.ToDisplayString());
        }
    }

    private void Report(DiagnosticDescriptor descriptor, string path, params object[] arguments)
    {
        var messageArguments = new List<object> { symbol.ToDisplayString(), path };
        messageArguments.AddRange(arguments);

        var location = SymbolResolver.FindParameterLocation(symbol, syntax, path);
        diagnostics.Add(Diagnostic.Create(descriptor, location, messageArguments.ToArray()));
        rejected.Add(path);
    }
}
