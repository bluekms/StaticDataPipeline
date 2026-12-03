using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal static class ForeignKeyAttributeValidator
{
    public static bool Validate(
        ImmutableArray<TableInfo> tables,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        Dictionary<INamedTypeSymbol, ImmutableArray<ParameterAnalysis>> recordParameters,
        List<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        var recordSymbols = tables
            .Where(static table => table.RecordSymbol is not null)
            .GroupBy<TableInfo, INamedTypeSymbol>(static table => table.RecordSymbol!, SymbolEqualityComparer.Default)
            .Select(static tablesOfRecord => tablesOfRecord.Key)
            .ToList();

        var validatedRecords = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var validatedBrandings = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        var allValid = true;
        foreach (var recordSymbol in recordSymbols)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var primaryCtor = SymbolResolver.FindPrimaryConstructor(recordSymbol);
            if (primaryCtor is null)
            {
                continue;
            }

            var parameters = ForeignKeyAnalyzer.CollectRecordParameters(recordSymbol, primaryCtor, recordParameters, cancellationToken);
            allValid &= ValidateRecordTree(
                recordSymbol,
                parameters,
                recordsByTableSetParameter,
                validatedRecords,
                validatedBrandings,
                diagnostics);
        }

        return allValid;
    }

    private static bool ValidateRecordTree(
        INamedTypeSymbol recordType,
        ImmutableArray<ParameterAnalysis> parameters,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        HashSet<INamedTypeSymbol> validatedRecords,
        HashSet<INamedTypeSymbol> validatedBrandings,
        List<Diagnostic> diagnostics)
    {
        var isFirstVisit = validatedRecords.Add(recordType);
        if (!isFirstVisit)
        {
            return true;
        }

        var valid = ValidateRecordForeignKeys(recordType, recordsByTableSetParameter, diagnostics);

        foreach (var parameter in parameters)
        {
            var position = FkNestedPosition.Find(parameter);
            if (position is null)
            {
                continue;
            }

            var nestedType = position.Nested.Symbol;
            if (position.Nested.IsTypeBrandingRecord)
            {
                var isFirstBrandingVisit = validatedBrandings.Add(nestedType);
                if (isFirstBrandingVisit)
                {
                    valid &= ValidateTypeBrandingRecord(nestedType, diagnostics);
                }

                continue;
            }

            valid &= ValidateRecordTree(
                nestedType,
                position.Nested.Parameters,
                recordsByTableSetParameter,
                validatedRecords,
                validatedBrandings,
                diagnostics);
        }

        return valid;
    }

    private static bool ValidateTypeBrandingRecord(INamedTypeSymbol brandingType, List<Diagnostic> diagnostics)
    {
        var primaryCtor = SymbolResolver.FindPrimaryConstructor(brandingType);
        if (primaryCtor is null)
        {
            return true;
        }

        var valueParam = primaryCtor.Parameters[0];
        var reportedAttributes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var attr in valueParam.GetAttributes())
        {
            if (!SdpAttributeNames.IsSdpAttribute(attr))
            {
                continue;
            }

            var attributeName = attr.AttributeClass!.Name;
            if (attributeName is not (SdpAttributeNames.ForeignKey or SdpAttributeNames.SwitchForeignKey))
            {
                continue;
            }

            var isNewAttribute = reportedAttributes.Add(attributeName);
            if (!isNewAttribute)
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.ForeignKeyInsideTypeBrandingRecord,
                ParameterLocation(valueParam),
                EmitHelper.DisplayNameWithoutNullable(brandingType),
                valueParam.Name,
                attributeName.Substring(0, attributeName.Length - "Attribute".Length)));
        }

        return reportedAttributes.Count == 0;
    }

    private static bool ValidateRecordForeignKeys(
        INamedTypeSymbol recordType,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        List<Diagnostic> diagnostics)
    {
        var primaryCtor = SymbolResolver.FindPrimaryConstructor(recordType);
        if (primaryCtor is null)
        {
            return true;
        }

        var valid = true;

        foreach (var param in primaryCtor.Parameters)
        {
            // [ForeignKey] 는 파라미터에 하나만 붙는다. 둘 이상이면 컴파일러가 CS0579 로 프로젝트 빌드를 멈춘다.
            AttributeData? foreignKey = null;
            var switchFkAttrs = new List<AttributeData>();
            var isIgnored = false;

            foreach (var attr in param.GetAttributes())
            {
                if (!SdpAttributeNames.IsSdpAttribute(attr))
                {
                    continue;
                }

                if (attr.AttributeClass!.Name == SdpAttributeNames.ForeignKey)
                {
                    foreignKey ??= attr;
                }
                else if (attr.AttributeClass.Name == SdpAttributeNames.SwitchForeignKey)
                {
                    switchFkAttrs.Add(attr);
                }
                else if (attr.AttributeClass.Name == SdpAttributeNames.Ignore)
                {
                    isIgnored = true;
                }
            }

            if (isIgnored)
            {
                valid &= ValidateIgnoredParameter(recordType, param, foreignKey, switchFkAttrs, diagnostics);

                continue;
            }

            if (foreignKey is not null && switchFkAttrs.Count > 0)
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.ForeignKeySwitchConflict,
                    ParameterLocation(param),
                    EmitHelper.DisplayNameWithoutNullable(recordType),
                    param.Name));

                valid = false;
            }

            if (foreignKey is not null)
            {
                ForeignKeyTargetValidator.Validate(foreignKey, param, recordsByTableSetParameter, diagnostics);
            }

            if (switchFkAttrs.Count > 0)
            {
                foreach (var attr in switchFkAttrs)
                {
                    SwitchForeignKeyValidator.ValidateTarget(attr, param, recordsByTableSetParameter, diagnostics);
                }

                SwitchForeignKeyValidator.ValidateConditionUniqueness(recordType, param, switchFkAttrs, diagnostics);

                SwitchForeignKeyValidator.ValidateConditionColumnExists(recordType, param, switchFkAttrs, diagnostics);

                var consistent = SwitchForeignKeyValidator
                    .ValidateConditionColumnConsistency(recordType, param, switchFkAttrs, diagnostics);
                valid &= consistent;

                if (consistent)
                {
                    SwitchForeignKeyConditionValueValidator.Validate(recordType, param, switchFkAttrs, diagnostics);

                    SwitchForeignKeyValidator
                        .ValidateConditionValueEquivalence(recordType, param, switchFkAttrs, diagnostics);
                }
            }
        }

        return valid;
    }

    private static bool ValidateIgnoredParameter(
        INamedTypeSymbol recordType,
        IParameterSymbol param,
        AttributeData? foreignKey,
        List<AttributeData> switchFkAttrs,
        List<Diagnostic> diagnostics)
    {
        var valid = true;

        if (foreignKey is not null)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.ForeignKeyOnIgnoredParameter,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                param.Name,
                "ForeignKey"));

            valid = false;
        }

        if (switchFkAttrs.Count > 0)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.ForeignKeyOnIgnoredParameter,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                param.Name,
                "SwitchForeignKey"));

            valid = false;
        }

        return valid;
    }

    private static Location ParameterLocation(IParameterSymbol param)
        => param.Locations.FirstOrDefault() ?? Location.None;
}
