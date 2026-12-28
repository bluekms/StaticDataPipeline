using System.Text;
using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal static class FkTargetSetEmitter
{
    public static FkTargetSets Emit(
        StringBuilder sb,
        string tableSetParameter,
        List<FkParameter> fkParameters,
        string indent)
    {
        var targetSets = new FkTargetSets();

        foreach (var fkParameter in fkParameters)
        {
            var valueTypeName = fkParameter.ValueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var isValueNullable = TypeClassifier.IsNullable(fkParameter.ValueType);
            foreach (var branch in fkParameter.Branches)
            {
                if (targetSets.Contains(branch, valueTypeName))
                {
                    continue;
                }

                var setVariable = targetSets.Add(branch, valueTypeName);

                var isSelfReference = branch.TableSetParameter == tableSetParameter;
                var targetRecords = isSelfReference
                    ? "__records"
                    : "tableSet." + EmitHelper.EscapeIdentifier(branch.TableSetParameter) + ".Records";
                EmitFkTargetSet(sb, branch, valueTypeName, isValueNullable, setVariable, targetRecords, indent);
            }
        }

        return targetSets;
    }

    private static void EmitFkTargetSet(
        StringBuilder sb,
        FkBranch branch,
        string valueTypeName,
        bool isValueNullable,
        string setVariable,
        string targetRecords,
        string indent)
    {
        // string 컬럼이 enum 키를 가리키면 집합은 enum 값으로 모으고, 행을 검사할 때 셀을 enum 값으로 바꿔 찾는다.
        var enumType = branch.Target.TargetEnumParsedFromString;
        var elementTypeName = enumType is null
            ? valueTypeName
            : enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        sb.Append(indent).Append("var ").Append(setVariable)
            .Append(" = new global::System.Collections.Generic.HashSet<").Append(elementTypeName).AppendLine(">();");
        sb.Append(indent).Append("foreach (var __t in ").Append(targetRecords).AppendLine(")");
        sb.Append(indent).AppendLine("{");

        // 외래 키 컬럼이 non-nullable 인데 타겟 값이 비어 있을 수 있으면([SwitchForeignKey] 만 가능) 빈 행을 건너뛴다.
        // enum 값의 집합도 null 을 담지 못하므로 같은 방식으로 건너뛴다.
        var inner = indent + "    ";
        var skipsNullTarget = branch.Target.TargetValueMayBeNull && (!isValueNullable || enumType is not null);
        var key = BuildTargetMemberAccess(branch);
        if (skipsNullTarget)
        {
            sb.Append(inner).Append("if (").Append(BuildNullableTargetAccess(branch)).AppendLine(" is not { } __k)");
            sb.Append(inner).AppendLine("{");
            sb.Append(inner).AppendLine("    continue;");
            sb.Append(inner).AppendLine("}");
            sb.AppendLine();
            key = "__k";
        }

        var value = branch.Target.CastsTargetEnumToValueType
            ? "(" + valueTypeName + ")(" + key + ")"
            : key;
        sb.Append(inner).Append(setVariable).Append(".Add(").Append(value).AppendLine(");");
        sb.Append(indent).AppendLine("}");
        sb.AppendLine();

        if (enumType is not null)
        {
            EmitEnumCellParser(sb, enumType, EnumCellParserName(setVariable), branch.Target.IsTargetKey, indent);
        }
    }

    public static string EnumCellParserName(string setVariable)
    {
        return setVariable + "_TryParse";
    }

    // enum 셀과 같은 규칙으로 string 셀을 enum 값으로 바꾼다. 받는 표기는 CsvMapperEmitter.BuildEnumCellCases 와 그 밖의 정수다.
    // 키가 아닌 컬럼을 가리키면 그 컬럼의 셀처럼 멤버 이름만 받는다.
    // Enum.TryParse 는 AOT 빌드에서 리플렉션이 제거되어 동작하지 않으므로 switch 로 쓴다.
    private static void EmitEnumCellParser(
        StringBuilder sb,
        INamedTypeSymbol enumType,
        string parserName,
        bool readsNumber,
        string indent)
    {
        var enumTypeName = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var underlyingTypeName = enumType.EnumUnderlyingType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        sb.Append(indent).Append("static bool ").Append(parserName).Append("(string value, out ")
            .Append(enumTypeName).AppendLine(" result)");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).AppendLine("    switch (value)");
        sb.Append(indent).AppendLine("    {");

        foreach (var cellCase in CsvMapperEmitter.BuildEnumCellCases(enumType))
        {
            sb.Append(indent).Append("        case \"").Append(cellCase.MemberName).AppendLine("\":");
            if (readsNumber && cellCase.NumericLabel is not null)
            {
                sb.Append(indent).Append("        case \"").Append(cellCase.NumericLabel).AppendLine("\":");
            }

            var memberName = EmitHelper.EscapeIdentifier(cellCase.MemberName);
            sb.Append(indent).Append("            result = ").Append(enumTypeName).Append('.').Append(memberName)
                .AppendLine(";");
            sb.Append(indent).AppendLine("            return true;");
        }

        sb.Append(indent).AppendLine("        default:");
        if (!readsNumber)
        {
            sb.Append(indent).AppendLine("            result = default;");
            sb.Append(indent).AppendLine("            return false;");
            sb.Append(indent).AppendLine("    }");
            sb.Append(indent).AppendLine("}");
            sb.AppendLine();

            return;
        }

        sb.Append(indent).Append("            var __parsed = ").Append(underlyingTypeName)
            .Append(".TryParse(value, global::System.Globalization.NumberStyles.AllowLeadingSign, ")
            .AppendLine("global::System.Globalization.CultureInfo.InvariantCulture, out var __number);");
        sb.Append(indent).Append("            result = (").Append(enumTypeName).AppendLine(")__number;");
        sb.Append(indent).AppendLine("            return __parsed;");
        sb.Append(indent).AppendLine("    }");
        sb.Append(indent).AppendLine("}");
        sb.AppendLine();
    }

    private static string BuildTargetMemberAccess(FkBranch branch)
    {
        var access = "__t." + EmitHelper.EscapeIdentifier(branch.TargetColumn);
        if (!branch.Target.IsTargetNullable)
        {
            if (branch.Target.TargetUnwrapMember is { } unwrapMember)
            {
                access += "." + EmitHelper.EscapeIdentifier(unwrapMember);
            }

            return access;
        }

        // 타겟 컬럼이 nullable 이고 값이 참조 타입이면 HashSet<T>.Add 가 CS8604 경고를 낸다.
        // null 이 집합에 들어가도 외래 키 값이 null 인 행은 검사를 건너뛰므로 결과는 같다.
        if (branch.Target.TargetUnwrapMember is { } nullableUnwrapMember)
        {
            return "(" + access + "?." + EmitHelper.EscapeIdentifier(nullableUnwrapMember) + ")!";
        }

        return access + "!";
    }

    private static string BuildNullableTargetAccess(FkBranch branch)
    {
        var access = "__t." + EmitHelper.EscapeIdentifier(branch.TargetColumn);
        if (branch.Target.TargetUnwrapMember is not { } unwrapMember)
        {
            return access;
        }

        var memberAccess = branch.Target.IsTargetNullable ? "?." : ".";

        return access + memberAccess + EmitHelper.EscapeIdentifier(unwrapMember);
    }
}
