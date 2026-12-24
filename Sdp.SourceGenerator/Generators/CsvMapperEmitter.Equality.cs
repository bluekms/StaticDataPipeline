using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;

namespace Sdp.SourceGenerator.Generators;

internal static partial class CsvMapperEmitter
{
    private const string ComparerPrefix = "__Comparer_";

    // 레코드의 Equals 는 ImmutableArray, FrozenSet, FrozenDictionary 파라미터를 참조로 견준다.
    // 그래서 컬렉션 파라미터를 가진 레코드가 Set 의 원소나 Dictionary 의 키이면 값이 같아도 중복으로 잡히지 않는다.
    private static bool NeedsValueComparer(NestedRecordInfo nested)
    {
        // Equals 를 직접 선언한 레코드는 그 정의대로 견준다.
        foreach (var equals in nested.Symbol.GetMembers("Equals").OfType<IMethodSymbol>())
        {
            var isDeclaredTypedEquals = !equals.IsImplicitlyDeclared
                && equals.Parameters.Length == 1
                && SymbolEqualityComparer.Default.Equals(equals.Parameters[0].Type, nested.Symbol);
            if (isDeclaredTypedEquals)
            {
                return false;
            }
        }

        foreach (var param in nested.Parameters)
        {
            if (param.IsIgnored)
            {
                continue;
            }

            if (param.Collection is not null)
            {
                return true;
            }

            if (param.Nested is { } inner && NeedsValueComparer(inner))
            {
                return true;
            }
        }

        return false;
    }

    private static string? ComparerInstance(NestedRecordInfo? nested, Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        if (nested is null || !NeedsValueComparer(nested))
        {
            return null;
        }

        return ComparerPrefix + nestedTokens[nested.Symbol] + ".Instance";
    }

    private static string ComparerExpression(
        ITypeSymbol type,
        NestedRecordInfo? nested,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var comparerInstance = ComparerInstance(nested, nestedTokens);
        if (comparerInstance is not null)
        {
            return comparerInstance;
        }

        return "global::System.Collections.Generic.EqualityComparer<" + ComparedTypeName(type) + ">.Default";
    }

    // FullyQualifiedFormat 은 참조 타입의 ? 를 찍지 않는다.
    private static string ComparedTypeName(ITypeSymbol type)
    {
        var name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var isAnnotatedReference = type.IsReferenceType && type.NullableAnnotation == NullableAnnotation.Annotated;

        return isAnnotatedReference ? name + "?" : name;
    }

    private static void EmitComparers(
        StringBuilder sb,
        ImmutableArray<ParameterAnalysis> parameters,
        string indent,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var comparedRecords = new List<NestedRecordInfo>();
        var comparedSymbols = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        CollectComparedRecords(parameters, isCompared: false, comparedRecords, comparedSymbols);

        foreach (var nested in comparedRecords)
        {
            sb.AppendLine();
            EmitComparer(sb, nested, indent, nestedTokens);
        }
    }

    private static void CollectComparedRecords(
        ImmutableArray<ParameterAnalysis> parameters,
        bool isCompared,
        List<NestedRecordInfo> comparedRecords,
        HashSet<INamedTypeSymbol> comparedSymbols)
    {
        foreach (var param in parameters)
        {
            if (param.IsIgnored)
            {
                continue;
            }

            if (param.Nested is { } nested)
            {
                CollectComparedRecord(nested, isCompared, comparedRecords, comparedSymbols);
            }

            if (param.Collection is not { } collection)
            {
                continue;
            }

            if (collection.ElementNested is { } elementNested)
            {
                var isSetElement = collection.Kind == CollectionKind.FrozenSet;
                CollectComparedRecord(elementNested, isCompared || isSetElement, comparedRecords, comparedSymbols);
            }

            if (collection.ValueNested is { } valueNested)
            {
                CollectComparedRecord(valueNested, isCompared, comparedRecords, comparedSymbols);
                var keyParam = valueNested.Parameters.FirstOrDefault(static nestedParameter => nestedParameter.IsKey);
                if (keyParam?.Nested is { } keyNested)
                {
                    CollectComparedRecord(keyNested, isCompared: true, comparedRecords, comparedSymbols);
                }
            }
        }
    }

    private static void CollectComparedRecord(
        NestedRecordInfo nested,
        bool isCompared,
        List<NestedRecordInfo> comparedRecords,
        HashSet<INamedTypeSymbol> comparedSymbols)
    {
        if (!isCompared || !NeedsValueComparer(nested))
        {
            CollectComparedRecords(nested.Parameters, isCompared: false, comparedRecords, comparedSymbols);

            return;
        }

        if (!comparedSymbols.Add(nested.Symbol))
        {
            return;
        }

        comparedRecords.Add(nested);
        CollectComparedRecords(nested.Parameters, isCompared: true, comparedRecords, comparedSymbols);
    }

    private static void EmitComparer(
        StringBuilder sb,
        NestedRecordInfo nested,
        string indent,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var typeFullName = nested.Symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var className = ComparerPrefix + nestedTokens[nested.Symbol];
        var argumentTypeName = nested.Symbol.IsValueType ? typeFullName : typeFullName + "?";
        var comparedParameters = nested.Parameters
            .Where(static param => !param.IsIgnored)
            .ToList();

        sb.Append(indent).Append("private sealed class ").Append(className)
            .Append(" : global::System.Collections.Generic.IEqualityComparer<").Append(typeFullName).AppendLine(">");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).Append("    public static readonly ").Append(className).Append(" Instance = new ").Append(className).AppendLine("();");
        sb.AppendLine();
        sb.Append(indent).Append("    public bool Equals(").Append(argumentTypeName).Append(" x, ").Append(argumentTypeName).AppendLine(" y)");
        sb.Append(indent).AppendLine("    {");
        if (!nested.Symbol.IsValueType)
        {
            sb.Append(indent).AppendLine("        if (x is null || y is null)");
            sb.Append(indent).AppendLine("        {");
            sb.Append(indent).AppendLine("            return x is null && y is null;");
            sb.Append(indent).AppendLine("        }");
            sb.AppendLine();
        }

        for (var i = 0; i < comparedParameters.Count; i++)
        {
            sb.Append(indent).Append(i == 0 ? "        return " : "            && ")
                .Append(ParameterEqualsExpression(comparedParameters[i], nestedTokens))
                .AppendLine(i == comparedParameters.Count - 1 ? ";" : string.Empty);
        }

        sb.Append(indent).AppendLine("    }");
        sb.AppendLine();
        sb.Append(indent).Append("    public int GetHashCode(").Append(typeFullName).AppendLine(" obj)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        var hash = new global::System.HashCode();");
        foreach (var param in comparedParameters)
        {
            sb.Append(indent).Append("        ").AppendLine(ParameterHashStatement(param, nestedTokens));
        }

        sb.Append(indent).AppendLine("        return hash.ToHashCode();");
        sb.Append(indent).AppendLine("    }");
        sb.Append(indent).AppendLine("}");
    }

    private static string ParameterEqualsExpression(ParameterAnalysis param, Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var member = EmitHelper.EscapeIdentifier(param.Name);
        var left = "x." + member;
        var right = "y." + member;
        if (param.Collection is not { } collection)
        {
            return $"{ComparerExpression(param.Type, param.Nested, nestedTokens)}.Equals({left}, {right})";
        }

        var elementTypeName = ComparedTypeName(collection.ElementType);
        switch (collection.Kind)
        {
            case CollectionKind.ImmutableArray:
            case CollectionKind.SingleColumnImmutableArray:
            {
                var elementComparer = ComparerExpression(collection.ElementType, collection.ElementNested, nestedTokens);

                return $"global::System.Linq.ImmutableArrayExtensions.SequenceEqual<{elementTypeName}, {elementTypeName}>({left}, {right}, {elementComparer})";
            }

            case CollectionKind.FrozenSet:
            case CollectionKind.SingleColumnFrozenSet:
            {
                var elementComparer = ComparerExpression(collection.ElementType, collection.ElementNested, nestedTokens);

                return $"{left}.Count == {right}.Count && global::System.Linq.Enumerable.All<{elementTypeName}>({left}, __a => global::System.Linq.Enumerable.Contains<{elementTypeName}>({right}, __a, {elementComparer}))";
            }

            case CollectionKind.FrozenDictionary:
            {
                // 두 Dictionary 모두 키가 겹치지 않으므로, 개수가 같고 한쪽의 쌍이 모두 다른 쪽에 있으면 같다.
                var keyParam = collection.ValueNested!.Parameters.Single(static nestedParameter => nestedParameter.IsKey);
                var keyComparer = ComparerExpression(collection.KeyType!, keyParam.Nested, nestedTokens);
                var valueComparer = ComparerExpression(collection.ElementType, collection.ValueNested, nestedTokens);

                return $"{left}.Count == {right}.Count && global::System.Linq.Enumerable.All({left}, __a => global::System.Linq.Enumerable.Any({right}, __b => {keyComparer}.Equals(__a.Key, __b.Key) && {valueComparer}.Equals(__a.Value, __b.Value)))";
            }

            default:
                throw new InvalidOperationException(FormattableString.Invariant(
                    $"Unsupported collection kind: {collection.Kind}"));
        }
    }

    // Set 과 Dictionary 는 원소의 순서가 정해져 있지 않아 개수만 넣는다.
    private static string ParameterHashStatement(ParameterAnalysis param, Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var access = "obj." + EmitHelper.EscapeIdentifier(param.Name);
        if (param.Collection is not { } collection)
        {
            return $"hash.Add({access}, {ComparerExpression(param.Type, param.Nested, nestedTokens)});";
        }

        if (collection.Kind is CollectionKind.ImmutableArray or CollectionKind.SingleColumnImmutableArray)
        {
            var elementComparer = ComparerExpression(collection.ElementType, collection.ElementNested, nestedTokens);

            return $"foreach (var __v in {access}) {{ hash.Add(__v, {elementComparer}); }}";
        }

        return $"hash.Add({access}.Count);";
    }
}
