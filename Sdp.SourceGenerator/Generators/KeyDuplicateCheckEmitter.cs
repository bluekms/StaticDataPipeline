using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

internal static class KeyDuplicateCheckEmitter
{
    public static void Emit(StringBuilder sb, INamedTypeSymbol recordSymbol, string sourceExpression, string indent)
    {
        var keyParameter = KeyParameterResolver.Find(recordSymbol);
        if (keyParameter is null)
        {
            return;
        }

        var keyTypeName = keyParameter.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var keyAccess = "__r." + EmitHelper.EscapeIdentifier(keyParameter.Name);
        var keyParts = KeyParameterResolver.FlattenKey(keyParameter, "__r");
        var keyColumnLiterals = keyParts.Select(static part => SymbolDisplay.FormatLiteral(part.Path, quote: true));
        var keyColumns = "new string[] { " + string.Join(", ", keyColumnLiterals) + " }";
        var keyValues = KeyParameterResolver.ValueArrayExpression(keyParts);

        sb.Append(indent).Append("var __keys = new global::System.Collections.Generic.HashSet<").Append(keyTypeName).AppendLine(">();");
        sb.Append(indent).AppendLine("foreach (var __r in records)");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).Append("    if (!__keys.Add(").Append(keyAccess).AppendLine("))");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        throw global::Sdp.Manager.TableSetLoaderHelper.DuplicateKeyError(");
        sb.Append(indent).Append("            ").Append(sourceExpression).Append(", ").Append(keyColumns).AppendLine(",");
        sb.Append(indent).Append("            ").Append(keyValues).AppendLine(");");
        sb.Append(indent).AppendLine("    }");
        sb.Append(indent).AppendLine("}");
        sb.AppendLine();
    }
}
