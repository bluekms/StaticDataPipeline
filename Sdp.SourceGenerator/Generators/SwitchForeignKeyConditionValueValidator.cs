using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal static class SwitchForeignKeyConditionValueValidator
{
    public static void Validate(
        INamedTypeSymbol recordType,
        IParameterSymbol param,
        List<AttributeData> switchFkAttrs,
        List<Diagnostic> diagnostics)
    {
        var firstArgs = switchFkAttrs[0].ConstructorArguments;
        if (firstArgs.Length < 1 || firstArgs[0].Value is not string conditionColumn)
        {
            return;
        }

        var conditionParameter = SwitchForeignKeyConditionLiteralBuilder.FindConditionParameter(recordType, conditionColumn);
        if (conditionParameter is null)
        {
            return;
        }

        var conditionType = TypeClassifier.UnwrapNullable(conditionParameter.Type);
        var conditionCollection = TypeClassifier.ClassifyCollection(conditionType);
        if (conditionCollection is not null)
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SwitchForeignKeyConditionColumnIsCollection,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                conditionColumn,
                conditionType.ToDisplayString(),
                param.Name));

            return;
        }

        if (!SwitchForeignKeyConditionLiteralBuilder.IsScalarConditionType(conditionType))
        {
            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SwitchForeignKeyConditionColumnTypeNotSupported,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                conditionColumn,
                conditionType.ToDisplayString(),
                param.Name));

            return;
        }

        if (conditionType.TypeKind == TypeKind.Enum && conditionType is INamedTypeSymbol enumType)
        {
            ValidateEnumConditionValue(
                recordType, param, switchFkAttrs, conditionColumn, enumType, diagnostics);
        }
        else if (IsIntegralType(conditionType.SpecialType))
        {
            ValidateIntegralConditionValue(
                recordType, param, switchFkAttrs, conditionColumn, conditionType, diagnostics);
        }
        else if (conditionType.SpecialType == SpecialType.System_Boolean)
        {
            ValidateBoolConditionValue(recordType, param, switchFkAttrs, conditionColumn, diagnostics);
        }
        else if (conditionType.SpecialType == SpecialType.System_Char)
        {
            ValidateCharConditionValue(recordType, param, switchFkAttrs, conditionColumn, diagnostics);
        }
        else if (TypeClassifier.ClassifyScalar(conditionType) == ScalarKind.Guid)
        {
            ValidateGuidConditionValue(recordType, param, switchFkAttrs, conditionColumn, diagnostics);
        }
        else
        {
            ValidateParsableConditionValue(recordType, param, switchFkAttrs, conditionColumn, conditionType, diagnostics);
        }
    }

    private static void ValidateParsableConditionValue(
        INamedTypeSymbol recordType,
        IParameterSymbol param,
        List<AttributeData> switchFkAttrs,
        string conditionColumn,
        ITypeSymbol conditionType,
        List<Diagnostic> diagnostics)
    {
        SwitchForeignKeyConditionLiteralBuilder.ReadFormats(recordType, conditionColumn, out var dateTimeFormat, out var timeSpanFormat);

        foreach (var attr in switchFkAttrs)
        {
            var args = attr.ConstructorArguments;
            if (args.Length < 2 || args[1].Value is not string conditionValue)
            {
                continue;
            }

            var literal = SwitchForeignKeyConditionLiteralBuilder.TryBuild(conditionType, conditionColumn, conditionValue, dateTimeFormat, timeSpanFormat);
            if (literal is not null)
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SwitchForeignKeyConditionValueNotParsable,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                conditionValue,
                conditionColumn,
                conditionType.ToDisplayString(),
                param.Name));
        }
    }

    private static void ValidateEnumConditionValue(
        INamedTypeSymbol recordType,
        IParameterSymbol param,
        List<AttributeData> switchFkAttrs,
        string conditionColumn,
        INamedTypeSymbol enumType,
        List<Diagnostic> diagnostics)
    {
        var memberNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in enumType.GetMembers().OfType<IFieldSymbol>())
        {
            if (member.IsConst)
            {
                memberNames.Add(member.Name);
            }
        }

        foreach (var attr in switchFkAttrs)
        {
            var args = attr.ConstructorArguments;
            if (args.Length < 2 || args[1].Value is not string conditionValue)
            {
                continue;
            }

            if (memberNames.Contains(conditionValue) || IsParsableEnumNumeric(enumType, conditionValue))
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SwitchForeignKeyConditionValueInvalid,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                conditionValue,
                conditionColumn,
                enumType.ToDisplayString(),
                param.Name));
        }
    }

    private static void ValidateIntegralConditionValue(
        INamedTypeSymbol recordType,
        IParameterSymbol param,
        List<AttributeData> switchFkAttrs,
        string conditionColumn,
        ITypeSymbol conditionType,
        List<Diagnostic> diagnostics)
    {
        foreach (var attr in switchFkAttrs)
        {
            var args = attr.ConstructorArguments;
            if (args.Length < 2 || args[1].Value is not string conditionValue)
            {
                continue;
            }

            if (conditionType.SpecialType == SpecialType.System_UInt64)
            {
                if (ulong.TryParse(
                    conditionValue,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out _))
                {
                    continue;
                }
            }
            else
            {
                var parsed = long.TryParse(
                    conditionValue,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var numeric);
                if (parsed && FitsInIntegralType(conditionType.SpecialType, numeric))
                {
                    continue;
                }
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SwitchForeignKeyIntegralConditionValueInvalid,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                conditionValue,
                conditionColumn,
                conditionType.ToDisplayString(),
                param.Name));
        }
    }

    private static void ValidateBoolConditionValue(
        INamedTypeSymbol recordType,
        IParameterSymbol param,
        List<AttributeData> switchFkAttrs,
        string conditionColumn,
        List<Diagnostic> diagnostics)
    {
        foreach (var attr in switchFkAttrs)
        {
            var args = attr.ConstructorArguments;
            if (args.Length < 2 || args[1].Value is not string conditionValue)
            {
                continue;
            }

            if (bool.TryParse(conditionValue, out _))
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SwitchForeignKeyBoolConditionValueInvalid,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                conditionValue,
                conditionColumn,
                param.Name));
        }
    }

    private static void ValidateCharConditionValue(
        INamedTypeSymbol recordType,
        IParameterSymbol param,
        List<AttributeData> switchFkAttrs,
        string conditionColumn,
        List<Diagnostic> diagnostics)
    {
        foreach (var attr in switchFkAttrs)
        {
            var args = attr.ConstructorArguments;
            if (args.Length < 2 || args[1].Value is not string conditionValue)
            {
                continue;
            }

            if (conditionValue.Length == 1)
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SwitchForeignKeyCharConditionValueInvalid,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                conditionValue,
                conditionColumn,
                param.Name));
        }
    }

    private static void ValidateGuidConditionValue(
        INamedTypeSymbol recordType,
        IParameterSymbol param,
        List<AttributeData> switchFkAttrs,
        string conditionColumn,
        List<Diagnostic> diagnostics)
    {
        foreach (var attr in switchFkAttrs)
        {
            var args = attr.ConstructorArguments;
            if (args.Length < 2 || args[1].Value is not string conditionValue)
            {
                continue;
            }

            if (Guid.TryParse(conditionValue, out _))
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                SdpDiagnostics.SwitchForeignKeyGuidConditionValueInvalid,
                ParameterLocation(param),
                EmitHelper.DisplayNameWithoutNullable(recordType),
                conditionValue,
                conditionColumn,
                param.Name));
        }
    }

    private static bool IsParsableEnumNumeric(INamedTypeSymbol enumType, string value)
    {
        if (enumType.EnumUnderlyingType!.SpecialType == SpecialType.System_UInt64)
        {
            return ulong.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out _);
        }

        var parsed = long.TryParse(
            value,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var numeric);
        if (!parsed)
        {
            return false;
        }

        return FitsInIntegralType(enumType.EnumUnderlyingType!.SpecialType, numeric);
    }

    public static bool FitsInIntegralType(SpecialType specialType, long value)
    {
        switch (specialType)
        {
            case SpecialType.System_SByte:
                return value >= sbyte.MinValue && value <= sbyte.MaxValue;
            case SpecialType.System_Byte:
                return value >= byte.MinValue && value <= byte.MaxValue;
            case SpecialType.System_Int16:
                return value >= short.MinValue && value <= short.MaxValue;
            case SpecialType.System_UInt16:
                return value >= ushort.MinValue && value <= ushort.MaxValue;
            case SpecialType.System_Int32:
                return value >= int.MinValue && value <= int.MaxValue;
            case SpecialType.System_UInt32:
                return value >= uint.MinValue && value <= uint.MaxValue;
            case SpecialType.System_Int64:
                return true;
            case SpecialType.System_UInt64:
                return value >= 0;
            default:
                return false;
        }
    }

    private static bool IsIntegralType(SpecialType specialType)
    {
        switch (specialType)
        {
            case SpecialType.System_SByte:
            case SpecialType.System_Byte:
            case SpecialType.System_Int16:
            case SpecialType.System_UInt16:
            case SpecialType.System_Int32:
            case SpecialType.System_UInt32:
            case SpecialType.System_Int64:
            case SpecialType.System_UInt64:
                return true;
            default:
                return false;
        }
    }

    private static Location ParameterLocation(IParameterSymbol param)
        => param.Locations.FirstOrDefault() ?? Location.None;
}
