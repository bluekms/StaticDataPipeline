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
            var parameterTypeFullyQualifiedName = fkParameter.ValueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            foreach (var branch in fkParameter.Branches)
            {
                if (targetSets.Contains(branch, parameterTypeFullyQualifiedName))
                {
                    continue;
                }

                var setVariable = targetSets.Add(branch, parameterTypeFullyQualifiedName);

                var isSelfReference = branch.TableSetParameter == tableSetParameter;
                var targetRecords = isSelfReference
                    ? "__records"
                    : "tableSet." + EmitHelper.EscapeIdentifier(branch.TableSetParameter) + ".Records";
                EmitFkTargetSet(sb, branch, parameterTypeFullyQualifiedName, setVariable, targetRecords, indent);
            }
        }

        return targetSets;
    }

    private static void EmitFkTargetSet(
        StringBuilder sb,
        FkBranch branch,
        string parameterTypeFullyQualifiedName,
        string setVariable,
        string targetRecords,
        string indent)
    {
        sb.Append(indent).Append("var ").Append(setVariable)
            .Append(" = new global::System.Collections.Generic.HashSet<").Append(parameterTypeFullyQualifiedName).AppendLine(">();");
        sb.Append(indent).Append("foreach (var __t in ").Append(targetRecords).AppendLine(")");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).Append("    ").Append(setVariable).Append(".Add(")
            .Append(BuildTargetValueAccess(branch)).AppendLine(");");
        sb.Append(indent).AppendLine("}");
        sb.AppendLine();
    }

    private static string BuildTargetValueAccess(FkBranch branch)
    {
        var access = "__t." + EmitHelper.EscapeIdentifier(branch.TargetColumn);
        if (!branch.IsTargetNullable)
        {
            if (branch.TargetUnwrapMember is { } unwrapMember)
            {
                access += "." + EmitHelper.EscapeIdentifier(unwrapMember);
            }

            return access;
        }

        // 타겟 컬럼이 nullable 이고 값이 참조 타입이면 HashSet<T>.Add 가 CS8604 경고를 낸다.
        // null 이 집합에 들어가도 외래 키 값이 null 인 행은 검사를 건너뛰므로 결과는 같다.
        if (branch.TargetUnwrapMember is { } nullableUnwrapMember)
        {
            return "(" + access + "?." + EmitHelper.EscapeIdentifier(nullableUnwrapMember) + ")!";
        }

        return access + "!";
    }
}
