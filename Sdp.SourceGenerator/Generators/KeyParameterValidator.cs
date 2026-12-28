using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sdp.SourceGenerator.Generators;

internal static class KeyParameterValidator
{
    public static void ValidateKeyUniqueness(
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

    public static void WarnKeyOnIgnoredParameters(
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

    public static HashSet<string> ValidateKeyNullability(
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

    public static void ValidateKeyEnumValues(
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
}
