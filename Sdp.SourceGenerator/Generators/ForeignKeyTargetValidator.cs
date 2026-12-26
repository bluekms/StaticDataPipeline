using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal static class ForeignKeyTargetValidator
{
    public static void Validate(
        AttributeData attr,
        IParameterSymbol param,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        List<Diagnostic> diagnostics)
    {
        var args = attr.ConstructorArguments;
        if (args.Length < 2 ||
            args[0].Value is not string tableSetName ||
            args[1].Value is not string columnName)
        {
            return;
        }

        ValidateColumn(tableSetName, columnName, param, recordsByTableSetParameter, diagnostics, allowsNullableTarget: false);
    }

    public static void ValidateColumn(
        string tableSetName,
        string columnName,
        IParameterSymbol param,
        Dictionary<string, INamedTypeSymbol?> recordsByTableSetParameter,
        List<Diagnostic> diagnostics,
        bool allowsNullableTarget)
    {
        var declaringRecord = param.ContainingType.ToDisplayString();
        if (!recordsByTableSetParameter.TryGetValue(tableSetName, out var targetRecord) || targetRecord is null)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.ForeignKeyTargetNotFound,
                ParameterLocation(param),
                tableSetName,
                declaringRecord,
                param.Name));

            return;
        }

        var targetCtor = SymbolResolver.FindPrimaryConstructor(targetRecord);
        if (targetCtor is null)
        {
            return;
        }

        var targetParam = targetCtor.Parameters
            .FirstOrDefault(candidate => candidate.Name == columnName);
        if (targetParam is null)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.ForeignKeyTargetColumnNotFound,
                ParameterLocation(param),
                columnName,
                targetRecord.ToDisplayString(),
                declaringRecord,
                param.Name));

            return;
        }

        if (targetParam.GetAttributes()
            .Any(static targetAttribute => SdpAttributeNames.IsSdpAttribute(targetAttribute) &&
                                    targetAttribute.AttributeClass!.Name == "SingleColumnCollectionAttribute"))
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.ForeignKeyTargetIsSingleColumnCollection,
                ParameterLocation(param),
                columnName,
                targetRecord.ToDisplayString(),
                declaringRecord,
                param.Name));

            return;
        }

        var fkValueType = FkTargetResolver.ResolveFkValueType(param.Type);
        var fkType = TypeClassifier.UnwrapNullable(fkValueType);
        var targetType = TypeClassifier.UnwrapNullable(targetParam.Type);
        var targetCollection = TypeClassifier.ClassifyCollection(targetType);
        if (targetCollection is not null)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.ForeignKeyTargetColumnIsCollection,
                ParameterLocation(param),
                columnName,
                targetRecord.ToDisplayString(),
                declaringRecord,
                param.Name));

            return;
        }

        var conversion = FkTargetResolver.ResolveTargetConversion(fkValueType, targetParam.Type);
        if (conversion is null)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.ForeignKeyColumnTypeMismatch,
                ParameterLocation(param),
                param.Name,
                fkType.ToDisplayString(),
                columnName,
                targetRecord.ToDisplayString(),
                DisplayWithEnumUnderlyingType(targetType),
                declaringRecord));

            return;
        }

        // enum 을 그대로 [Key] 로 쓰는 컬럼은 그 컬럼을 선언한 레코드에서 SDP0037 로 알린다.
        var readsEnumNumber = conversion.CastsEnumToValueType || conversion.EnumParsedFromString is not null;
        var isTargetKey = targetParam.GetAttributes()
            .Where(SdpAttributeNames.IsSdpAttribute)
            .Any(static targetAttribute => targetAttribute.AttributeClass!.Name == SdpAttributeNames.Key);
        var isReportedAtTarget = isTargetKey && conversion.BrandingValue is null;
        if (readsEnumNumber && !isReportedAtTarget)
        {
            var targetValueType = conversion.BrandingValue?.Type ?? targetParam.Type;
            var member = SymbolResolver.FindEnumMemberWithoutValue(targetValueType);
            if (member is not null)
            {
                diagnostics.Add(Diagnostic.Create(
                    SdpDiagnostics.ForeignKeyTargetEnumMemberWithoutValue,
                    ParameterLocation(param),
                    declaringRecord,
                    param.Name,
                    member.ContainingType.ToDisplayString(),
                    member.Name,
                    Convert.ToString(member.ConstantValue, CultureInfo.InvariantCulture),
                    targetRecord.ToDisplayString(),
                    columnName));
            }
        }

        // [SwitchForeignKey] 는 컬럼 하나가 여러 타겟을 가리켜 타겟마다 nullable 을 맞출 수 없으므로 nullable 타겟을 받는다.
        if (allowsNullableTarget)
        {
            return;
        }

        var brandingValue = conversion.BrandingValue;

        // FK, Target
        // int, int 통과
        // int?, int 통과
        // int? int? 통과
        // int, int? SDP0211 : 타겟 값이 외래 키 타입보다 표현력이 넓음
        if (!FkTargetResolver.IsNullabilityCompatible(fkValueType, targetParam.Type, brandingValue))
        {
            var targetTypeDisplay = targetParam.Type.ToDisplayString();
            if (brandingValue is not null)
            {
                targetTypeDisplay = FormattableString.Invariant(
                    $"{targetTypeDisplay}({brandingValue.Type.ToDisplayString()} {brandingValue.Name})");
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.ForeignKeyColumnTypeMismatch,
                ParameterLocation(param),
                param.Name,
                fkValueType.ToDisplayString(),
                columnName,
                targetRecord.ToDisplayString(),
                targetTypeDisplay,
                declaringRecord));
        }
    }

    private static string DisplayWithEnumUnderlyingType(ITypeSymbol type)
    {
        var display = type.ToDisplayString();
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlyingType })
        {
            return display;
        }

        return display + "(" + underlyingType.ToDisplayString() + ")";
    }

    private static Location ParameterLocation(IParameterSymbol param)
        => param.Locations.FirstOrDefault() ?? Location.None;
}
