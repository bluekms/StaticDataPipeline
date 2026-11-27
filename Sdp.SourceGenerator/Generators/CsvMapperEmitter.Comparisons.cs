using System.Collections.Immutable;
using System.Text;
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

                sb.AppendLine();
                sb.Append(indent).Append("    if (__record.").Append(EmitHelper.EscapeIdentifier(param.Name))
                    .Append(' ').Append(ColumnComparisonNames.ViolationOperator(comparison.Kind)).Append(' ')
                    .Append("__record.").Append(EmitHelper.EscapeIdentifier(other.Name)).AppendLine(")");
                sb.Append(indent).AppendLine("    {");
                sb.Append(indent).AppendLine("        throw global::Sdp.Csv.CsvMapperHelper.ColumnComparisonFailed(");
                sb.Append(indent).Append("            ")
                    .Append(SymbolDisplay.FormatLiteral(comparison.Kind.ToString(), quote: true)).AppendLine(",");
                sb.Append(indent).Append("            ").Append(columnExpr).AppendLine(",");
                sb.Append(indent).Append("            values[headers[").Append(columnExpr).AppendLine("]],");
                sb.Append(indent).Append("            ").Append(otherColumnExpr).AppendLine(",");
                sb.Append(indent).Append("            values[headers[").Append(otherColumnExpr).AppendLine("]]);");
                sb.Append(indent).AppendLine("    }");
            }
        }

        sb.AppendLine();
        sb.Append(indent).AppendLine("    return __record;");
    }

    private static string ColumnKeyExpression(ParameterAnalysis param, string? basePathVar)
    {
        var keyLiteral = SymbolDisplay.FormatLiteral(param.ColumnName, quote: true);
        if (basePathVar is null)
        {
            return keyLiteral;
        }

        return basePathVar + " + \".\" + " + keyLiteral;
    }
}
