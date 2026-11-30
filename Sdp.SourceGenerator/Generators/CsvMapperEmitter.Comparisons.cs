using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

internal static partial class CsvMapperEmitter
{
    private static bool HasColumnComparisons(ImmutableArray<ParameterAnalysis> parameters)
    {
        return parameters.Any(static x => x.Comparisons.Length > 0);
    }

    private static void EmitColumnComparisonChecks(
        StringBuilder sb,
        ImmutableArray<ParameterAnalysis> parameters,
        string indent,
        string? basePathVar)
    {
        foreach (var param in parameters)
        {
            foreach (var comparison in param.Comparisons)
            {
                var other = parameters.First(x => x.Name == comparison.OtherParameterName);
                var columnExpr = ColumnKeyExpression(param, basePathVar);
                var otherColumnExpr = ColumnKeyExpression(other, basePathVar);
                var cellTextExpr = CellTextExpression(param, columnExpr);
                var otherCellTextExpr = CellTextExpression(other, otherColumnExpr);

                sb.AppendLine();
                sb.Append(indent).Append("    if (__record.").Append(EmitHelper.EscapeIdentifier(param.Name))
                    .Append(' ').Append(ColumnComparisonNames.ViolationOperator(comparison.Kind)).Append(' ')
                    .Append("__record.").Append(EmitHelper.EscapeIdentifier(other.Name)).AppendLine(")");
                sb.Append(indent).AppendLine("    {");
                sb.Append(indent).Append("        throw global::Sdp.Csv.CsvMapperHelper.Not").Append(comparison.Kind.ToString()).AppendLine("(");
                sb.Append(indent).Append("            ").Append(columnExpr).AppendLine(",");
                sb.Append(indent).Append("            ").Append(cellTextExpr).AppendLine(",");
                sb.Append(indent).Append("            ").Append(otherColumnExpr).AppendLine(",");
                sb.Append(indent).Append("            ").Append(otherCellTextExpr).AppendLine(");");
                sb.Append(indent).AppendLine("    }");
            }
        }

        sb.AppendLine();
        sb.Append(indent).AppendLine("    return __record;");
    }

    private static string CellTextExpression(ParameterAnalysis param, string columnExpr)
    {
        var cellExpr = "values[headers[" + columnExpr + "]]";
        if (param.Kind != ScalarKind.Enum)
        {
            return cellExpr;
        }

        // Enum 의 서식 기능을 거치지 않도록 기반 정수 타입으로 캐스팅해 글자로 바꾼다.
        var enumType = (INamedTypeSymbol)TypeClassifier.UnwrapNullable(param.Type);
        var underlyingType = enumType.EnumUnderlyingType!.ToDisplayString();
        var valueExpr = "__record." + EmitHelper.EscapeIdentifier(param.Name) + (param.IsNullable ? ".Value" : string.Empty);
        var numberExpr = "((" + underlyingType + ")" + valueExpr + ").ToString(global::System.Globalization.CultureInfo.InvariantCulture)";

        return "global::Sdp.Csv.CsvMapperHelper.EnumCellText(" + cellExpr + ", " + numberExpr + ")";
    }
}
