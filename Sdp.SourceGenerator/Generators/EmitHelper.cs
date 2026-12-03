using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

internal static class EmitHelper
{
    public static string GetTypeKeyword(INamedTypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Interface)
        {
            return "interface";
        }

        if (type.IsRecord)
        {
            return type.IsValueType ? "record struct" : "record";
        }

        if (type.IsValueType)
        {
            return "struct";
        }

        return "class";
    }

    public static string EscapeIdentifier(string name)
    {
        if (SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None)
        {
            return "@" + name;
        }

        return name;
    }

    // nullable 로 선언한 자리에서 얻은 심볼은 이름 끝에 ? 가 붙는다. 진단은 선언된 타입 자체를 가리키므로 뗀다.
    public static string DisplayNameWithoutNullable(ITypeSymbol type)
    {
        return type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString();
    }

    // 제네릭 인자에도 global:: 이 붙으므로 맨 앞만이 아니라 모두 뗀다.
    public static string WithoutGlobalQualifier(string fullyQualifiedName)
    {
        return fullyQualifiedName.Replace("global::", string.Empty);
    }

    public sealed record ContainingTypeScope(string Indent, int OpenedTypeCount, bool HasNamespace);

    // namespace는 유니티의 C# 9를 위해 block 형태로 연다
    public static ContainingTypeScope OpenNamespaceAndContainingTypes(StringBuilder sb, INamedTypeSymbol type)
    {
        var namespaceName = type.ContainingNamespace.IsGlobalNamespace
            ? string.Empty
            : type.ContainingNamespace.ToDisplayString();

        var indent = string.Empty;
        var hasNamespace = namespaceName.Length > 0;
        if (hasNamespace)
        {
            sb.Append("namespace ").AppendLine(namespaceName);
            sb.AppendLine("{");
            indent = "    ";
        }

        var outerChain = new List<INamedTypeSymbol>();
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
        {
            outerChain.Add(outer);
        }

        outerChain.Reverse();

        foreach (var outer in outerChain)
        {
            sb.Append(indent).Append("partial ").Append(GetTypeKeyword(outer)).Append(' ').AppendLine(EscapeIdentifier(outer.Name));
            sb.Append(indent).AppendLine("{");
            indent += "    ";
        }

        return new ContainingTypeScope(indent, outerChain.Count, hasNamespace);
    }

    public static void CloseContainingTypes(StringBuilder sb, ContainingTypeScope scope)
    {
        var indent = scope.Indent;
        for (var i = 0; i < scope.OpenedTypeCount; i++)
        {
            indent = indent.Substring(0, indent.Length - 4);
            sb.Append(indent).AppendLine("}");
        }

        if (scope.HasNamespace)
        {
            sb.AppendLine("}");
        }
    }
}
