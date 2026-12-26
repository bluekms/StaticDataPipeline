using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sdp.SourceGenerator.Generators;

internal sealed record IntervalInfo(
    ParameterAnalysis Start,
    ParameterAnalysis End,
    ParameterAnalysis? GroupBy,
    bool EndInclusive,
    bool AllowGap);

internal static class IntervalAnalyzer
{
    private const string GroupByProperty = "GroupBy";
    private const string EndInclusiveProperty = "EndInclusive";
    private const string AllowGapProperty = "AllowGap";

    public static bool HasIntervalAttribute(INamedTypeSymbol record)
    {
        return FindAttribute(record) is not null;
    }

    public static IntervalInfo? Analyze(
        INamedTypeSymbol symbol,
        RecordDeclarationSyntax syntax,
        ImmutableArray<ParameterAnalysis> parameters,
        List<Diagnostic> diagnostics)
    {
        var attribute = FindAttribute(symbol);
        if (attribute is null)
        {
            return null;
        }

        var attributeSyntax = attribute.ApplicationSyntaxReference?.GetSyntax();
        var location = attributeSyntax is null ? syntax.Identifier.GetLocation() : attributeSyntax.GetLocation();
        var recordName = symbol.ToDisplayString();
        var arguments = attribute.ConstructorArguments;
        var startName = arguments.Length > 0 ? arguments[0].Value as string : null;
        var endName = arguments.Length > 1 ? arguments[1].Value as string : null;
        var groupByName = NamedArgument(attribute, GroupByProperty) as string;
        var endInclusive = NamedArgument(attribute, EndInclusiveProperty) is true;
        var allowGap = NamedArgument(attribute, AllowGapProperty) is not false;

        var start = FindParameter(parameters, startName);
        var end = FindParameter(parameters, endName);
        var groupBy = groupByName is null ? null : FindParameter(parameters, groupByName);

        var missingNames = new List<string>();
        if (start is null)
        {
            missingNames.Add(startName ?? "null");
        }

        if (end is null)
        {
            missingNames.Add(endName ?? "null");
        }

        if (groupByName is not null && groupBy is null)
        {
            missingNames.Add(groupByName);
        }

        foreach (var missingName in missingNames)
        {
            diagnostics.Add(Diagnostic.Create(SdpDiagnostics.IntervalColumnNotFound, location, recordName, missingName));
        }

        if (start is null || end is null || missingNames.Count > 0)
        {
            return null;
        }

        if (start.Name == end.Name)
        {
            diagnostics.Add(Diagnostic.Create(SdpDiagnostics.IntervalColumnsMustDiffer, location, recordName, start.Name));

            return null;
        }

        var isValid = true;
        if (!AreBoundsSupported(start, end))
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.IntervalColumnTypeNotSupported,
                location,
                recordName,
                start.Name,
                start.Type.ToDisplayString(),
                end.Name,
                end.Type.ToDisplayString()));
            isValid = false;
        }
        else if (endInclusive && !allowGap && !TypeClassifier.IsInteger(start.Kind))
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.IntervalInclusiveGapRequiresInteger,
                location,
                recordName,
                start.Type.ToDisplayString()));
            isValid = false;
        }

        if (groupBy is not null && !IsGroupBySupported(groupBy))
        {
            diagnostics.Add(Diagnostic.Create(SdpDiagnostics.IntervalGroupByNotSupported, location, recordName, groupBy.Name));
            isValid = false;
        }

        if (!isValid)
        {
            return null;
        }

        return new IntervalInfo(start, end, groupBy, endInclusive, allowGap);
    }

    private static AttributeData? FindAttribute(INamedTypeSymbol record)
    {
        return record.GetAttributes()
            .Where(static x => SdpAttributeNames.IsSdpAttribute(x))
            .FirstOrDefault(static x => x.AttributeClass!.Name == SdpAttributeNames.Interval);
    }

    private static object? NamedArgument(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name)
            {
                return argument.Value.Value;
            }
        }

        return null;
    }

    private static ParameterAnalysis? FindParameter(ImmutableArray<ParameterAnalysis> parameters, string? name)
    {
        return parameters
            .Where(static x => !x.IsIgnored)
            .FirstOrDefault(x => x.Name == name);
    }

    private static bool AreBoundsSupported(ParameterAnalysis start, ParameterAnalysis end)
    {
        var isStartSingleValue = start.Collection is null && start.Nested is null;
        var isEndSingleValue = end.Collection is null && end.Nested is null;
        if (!isStartSingleValue || !isEndSingleValue)
        {
            return false;
        }

        if (start.IsNullable || !ColumnComparisonNames.IsComparableKind(start.Kind))
        {
            return false;
        }

        var endType = TypeClassifier.UnwrapNullable(end.Type);

        return SymbolEqualityComparer.Default.Equals(start.Type, endType);
    }

    private static bool IsGroupBySupported(ParameterAnalysis groupBy)
    {
        if (groupBy.Collection is not null || groupBy.IsNullable)
        {
            return false;
        }

        if (groupBy.Nested is { } nested)
        {
            return nested.IsTypeBrandingRecord;
        }

        return groupBy.Kind != ScalarKind.Unsupported;
    }
}
