using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

internal static partial class CsvMapperEmitter
{
    private static string ElementTypeName(CollectionInfo info)
    {
        if (info.ElementNested is { } nestedElement)
        {
            // FullyQualifiedFormat 은 참조 타입의 ? 를 찍지 않는다.
            var nestedElementName = nestedElement.Symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            return TypeClassifier.IsNullable(info.ElementType) ? nestedElementName + "?" : nestedElementName;
        }

        var keyword = info.ElementKind == ScalarKind.Enum
            ? TypeClassifier.UnwrapNullable(info.ElementType).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            : ScalarTypeKeyword(info.ElementKind);

        return TypeClassifier.IsNullable(info.ElementType) ? keyword + "?" : keyword;
    }

    private static string EmitColumnElementConversion(
        ParameterAnalysis param,
        string keyExpression,
        string ownerToken,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var info = param.Collection!;
        if (info.ElementNested is { } elementNested)
        {
            if (TypeClassifier.IsNullable(info.ElementType))
            {
                return $"{HelperName(NullableBrandingHelperPrefix, ownerToken, param.Name)}(headers, values, {keyExpression})";
            }

            return $"__MapNested_{nestedTokens[elementNested.Symbol]}(headers, values, {keyExpression})";
        }

        var valueExpr = $"values[headers[{keyExpression}]]";
        var baseConversion = EmitElementBaseConversion(info, valueExpr, keyExpression, param, ownerToken, nestedTokens);
        var converted = WrapValidations(param, baseConversion, keyExpression, ownerToken);

        if (TypeClassifier.IsNullable(info.ElementType) && param.NullString is not null)
        {
            var nullLiteral = SymbolDisplay.FormatLiteral(param.NullString, quote: true);

            return $"({valueExpr} == {nullLiteral} ? {EmitElementNullCast(info)} : {converted})";
        }

        return converted;
    }

    private static string EmitElementBaseConversion(
        CollectionInfo info,
        string valueExpr,
        string columnExpr,
        ParameterAnalysis param,
        string ownerToken,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        if (info.ElementKind == ScalarKind.Enum)
        {
            if (param.IsForeignKey)
            {
                return $"{HelperName(ForeignKeyElementEnumHelperPrefix, ownerToken, param.Name)}({valueExpr}, {columnExpr})";
            }

            var enumType = (INamedTypeSymbol)TypeClassifier.UnwrapNullable(info.ElementType);

            return $"__MapElementEnum_{nestedTokens[enumType]}({valueExpr}, {columnExpr})";
        }

        return EmitCellParse(info.ElementKind, valueExpr, columnExpr, param.DateTimeFormat, param.TimeSpanFormat);
    }

    private static string EmitElementNullCast(CollectionInfo info)
    {
        if (info.ElementKind == ScalarKind.Enum)
        {
            var enumName = TypeClassifier.UnwrapNullable(info.ElementType).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            return $"({enumName}?)null";
        }

        return $"({ScalarTypeKeyword(info.ElementKind)}?)null";
    }

    private static string? ElementFormat(ParameterAnalysis param)
    {
        return param.DateTimeFormat ?? param.TimeSpanFormat;
    }

    // 풀 것도 형식도 없는 값은 그대로 넘겨 런타임 도우미가 문화권 없이 적게 한다.
    private static string DuplicateValueExpression(ITypeSymbol valueType, string access, string? format)
    {
        var parts = KeyParameterResolver.Flatten(valueType, string.Empty, access, format, includeCollections: true);
        if (parts.Count == 1 && parts[0].Access == access && format is null)
        {
            return access;
        }

        return KeyParameterResolver.ValueArrayExpression(parts);
    }

    private static void EmitKeyVar(StringBuilder sb, string indent, string keyVar, string absoluteKey)
    {
        var absoluteKeyLiteral = SymbolDisplay.FormatLiteral(absoluteKey, quote: true);
        sb.Append(indent).Append("    var ").Append(keyVar)
            .Append(" = basePath.Length == 0 ? ").Append(absoluteKeyLiteral)
            .Append(" : basePath + \".\" + ").Append(absoluteKeyLiteral).AppendLine(";");
    }

    private static void EmitDynamicElementLoopBegin(StringBuilder sb, ParameterAnalysis param, string indent)
    {
        var info = param.Collection!;
        var minLength = info.MinLength ?? 1;
        var columnLiteral = SymbolDisplay.FormatLiteral(param.ColumnName, quote: true);
        sb.Append(indent).Append("    var __base = basePath.Length == 0 ? ").Append(columnLiteral)
            .Append(" : basePath + \".\" + ").Append(columnLiteral).AppendLine(";");
        sb.Append(indent).AppendLine("    var __prefix = __base + \"[\";");
        sb.Append(indent).AppendLine("    var __indices = new global::System.Collections.Generic.HashSet<int>();");
        sb.Append(indent).AppendLine("    var __max = -1;");
        sb.Append(indent).AppendLine("    foreach (var __h in headers.ColumnNames)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        if (!__h.StartsWith(__prefix, global::System.StringComparison.Ordinal)) { continue; }");
        sb.Append(indent).AppendLine("        var __close = __h.IndexOf(']', __prefix.Length);");
        sb.Append(indent).AppendLine("        if (__close < 0) { continue; }");
        sb.Append(indent).AppendLine("        if (!int.TryParse(__h.Substring(__prefix.Length, __close - __prefix.Length), global::System.Globalization.NumberStyles.None, global::System.Globalization.CultureInfo.InvariantCulture, out var __idx)) { continue; }");
        if (info.MaxLength is { } maxLength)
        {
            var maxLengthLiteral = maxLength.ToString(CultureInfo.InvariantCulture);
            sb.Append(indent).Append("        if (__idx >= ").Append(maxLengthLiteral)
                .Append(") throw global::Sdp.Csv.CsvMapperHelper.ColumnExceedsLength(__h, ").Append(maxLengthLiteral).AppendLine(", __base);");
        }

        sb.Append(indent).AppendLine("        __indices.Add(__idx);");
        sb.Append(indent).AppendLine("        if (__idx > __max) { __max = __idx; }");
        sb.Append(indent).AppendLine("    }");
        sb.AppendLine();

        // 모자란 첫 번호 컬럼을 headers 에서 찾게 해 '헤더가 없다' 는 오류로 알린다. [Length] 가 없으면 [0] 은 있어야 한다.
        if (minLength > 0)
        {
            sb.Append(indent).Append("    if (__indices.Count < ").Append(minLength.ToString(CultureInfo.InvariantCulture)).AppendLine(")");
            sb.Append(indent).AppendLine("    {");
            sb.Append(indent).AppendLine("        _ = headers[__base + \"[\" + __indices.Count.ToString(global::System.Globalization.CultureInfo.InvariantCulture) + \"]\"];");
            sb.Append(indent).AppendLine("    }");
            sb.AppendLine();
        }

        sb.Append(indent).AppendLine("    for (var __i = 0; __i < __indices.Count; __i++)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        if (!__indices.Contains(__i)) throw global::Sdp.Csv.CsvMapperHelper.NonContiguousIndex(__i, __max, __base);");
        sb.Append(indent).AppendLine("        var __ek = __base + \"[\" + __i.ToString(global::System.Globalization.CultureInfo.InvariantCulture) + \"]\";");
        sb.AppendLine();
    }

    private static void EmitFixedLengthExcessColumnCheck(StringBuilder sb, ParameterAnalysis param, string indent)
    {
        var columnLiteral = SymbolDisplay.FormatLiteral(param.ColumnName, quote: true);
        var lengthLiteral = param.Collection!.Length.ToString(CultureInfo.InvariantCulture);
        sb.Append(indent).Append("    var __base = basePath.Length == 0 ? ").Append(columnLiteral)
            .Append(" : basePath + \".\" + ").Append(columnLiteral).AppendLine(";");
        sb.Append(indent).AppendLine("    var __prefix = __base + \"[\";");
        sb.Append(indent).AppendLine("    foreach (var __h in headers.ColumnNames)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        if (!__h.StartsWith(__prefix, global::System.StringComparison.Ordinal)) { continue; }");
        sb.Append(indent).AppendLine("        var __close = __h.IndexOf(']', __prefix.Length);");
        sb.Append(indent).AppendLine("        if (__close < 0) { continue; }");
        sb.Append(indent).Append("        if (int.TryParse(__h.Substring(__prefix.Length, __close - __prefix.Length), global::System.Globalization.NumberStyles.None, global::System.Globalization.CultureInfo.InvariantCulture, out var __idx) && __idx >= ").Append(lengthLiteral)
            .Append(") throw global::Sdp.Csv.CsvMapperHelper.ColumnExceedsLength(__h, ").Append(lengthLiteral).AppendLine(", __base);");
        sb.Append(indent).AppendLine("    }");
        sb.AppendLine();
    }

    private static void EmitArrayHelper(
        StringBuilder sb,
        ParameterAnalysis param,
        string indent,
        string ownerToken,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var info = param.Collection!;
        var elementKeyword = ElementTypeName(info);

        sb.Append(indent).Append("private static global::System.Collections.Immutable.ImmutableArray<")
            .Append(elementKeyword)
            .Append("> ").Append(HelperName("__MapArray_", ownerToken, param.Name)).AppendLine("(");
        sb.Append(indent).AppendLine("    global::Sdp.Csv.CsvHeaderIndex headers,");
        sb.Append(indent).AppendLine("    string[] values,");
        sb.Append(indent).AppendLine("    string basePath)");
        sb.Append(indent).AppendLine("{");

        if (info.Length > 0)
        {
            EmitFixedLengthExcessColumnCheck(sb, param, indent);
            sb.Append(indent).Append("    var builder = global::System.Collections.Immutable.ImmutableArray.CreateBuilder<")
                .Append(elementKeyword).Append(">(").Append(info.Length).AppendLine(");");

            for (var i = 0; i < info.Length; i++)
            {
                var keyVar = "__k" + i.ToString(CultureInfo.InvariantCulture);
                EmitKeyVar(sb, indent, keyVar, param.ColumnName + "[" + i.ToString(CultureInfo.InvariantCulture) + "]");
                var conversion = EmitColumnElementConversion(param, keyVar, ownerToken, nestedTokens);
                sb.Append(indent).Append("    builder.Add(").Append(conversion).AppendLine(");");
            }

            sb.Append(indent).AppendLine("    return builder.MoveToImmutable();");
        }
        else
        {
            sb.Append(indent).Append("    var builder = global::System.Collections.Immutable.ImmutableArray.CreateBuilder<")
                .Append(elementKeyword).AppendLine(">();");
            EmitDynamicElementLoopBegin(sb, param, indent);
            sb.Append(indent).Append("        builder.Add(")
                .Append(EmitColumnElementConversion(param, "__ek", ownerToken, nestedTokens)).AppendLine(");");
            sb.Append(indent).AppendLine("    }");
            sb.Append(indent).AppendLine("    return builder.ToImmutable();");
        }

        sb.Append(indent).AppendLine("}");
    }

    private static void EmitSetHelper(
        StringBuilder sb,
        ParameterAnalysis param,
        string indent,
        string ownerToken,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var info = param.Collection!;
        var elementKeyword = ElementTypeName(info);
        var comparer = ComparerInstance(info.ElementNested, nestedTokens);

        sb.Append(indent).Append("private static global::System.Collections.Frozen.FrozenSet<")
            .Append(elementKeyword)
            .Append("> ").Append(HelperName("__MapSet_", ownerToken, param.Name)).AppendLine("(");
        sb.Append(indent).AppendLine("    global::Sdp.Csv.CsvHeaderIndex headers,");
        sb.Append(indent).AppendLine("    string[] values,");
        sb.Append(indent).AppendLine("    string basePath)");
        sb.Append(indent).AppendLine("{");

        if (info.Length > 0)
        {
            EmitFixedLengthExcessColumnCheck(sb, param, indent);
            sb.Append(indent).Append("    var set = new global::System.Collections.Generic.HashSet<")
                .Append(elementKeyword).Append(">(").Append(info.Length).Append(comparer is null ? string.Empty : ", " + comparer).AppendLine(");");

            for (var i = 0; i < info.Length; i++)
            {
                var keyVar = "__k" + i.ToString(CultureInfo.InvariantCulture);
                EmitKeyVar(sb, indent, keyVar, param.ColumnName + "[" + i.ToString(CultureInfo.InvariantCulture) + "]");
                var conversion = EmitColumnElementConversion(param, keyVar, ownerToken, nestedTokens);
                var elementVar = "__e" + i.ToString(CultureInfo.InvariantCulture);
                sb.Append(indent).Append("    var ").Append(elementVar).Append(" = ").Append(conversion).AppendLine(";");
                sb.Append(indent).Append("    if (!set.Add(").Append(elementVar)
                    .Append(")) throw global::Sdp.Csv.CsvMapperHelper.DuplicateSetValue(")
                    .Append(DuplicateValueExpression(info.ElementType, elementVar, ElementFormat(param))).AppendLine(", __base);");
            }
        }
        else
        {
            sb.Append(indent).Append("    var set = new global::System.Collections.Generic.HashSet<")
                .Append(elementKeyword).Append(">(").Append(comparer).AppendLine(");");
            EmitDynamicElementLoopBegin(sb, param, indent);
            sb.Append(indent).Append("        var __e = ")
                .Append(EmitColumnElementConversion(param, "__ek", ownerToken, nestedTokens)).AppendLine(";");
            sb.Append(indent).Append("        if (!set.Add(__e)) throw global::Sdp.Csv.CsvMapperHelper.DuplicateSetValue(")
                .Append(DuplicateValueExpression(info.ElementType, "__e", ElementFormat(param))).AppendLine(", __base);");
            sb.Append(indent).AppendLine("    }");
        }

        sb.Append(indent).AppendLine("    return global::System.Collections.Frozen.FrozenSet.ToFrozenSet(set);");
        sb.Append(indent).AppendLine("}");
    }

    private static void EmitDictHelper(
        StringBuilder sb,
        ParameterAnalysis param,
        string indent,
        string ownerToken,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var info = param.Collection!;
        var valueNested = info.ValueNested!;

        var keyKeyword = info.KeyKind is ScalarKind.Enum or ScalarKind.Unsupported
            ? info.KeyType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            : ScalarTypeKeyword(info.KeyKind);
        var valueFullName = valueNested.Symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var keyParam = valueNested.Parameters.Single(static nestedParameter => nestedParameter.IsKey);
        var keyMemberAccess = EmitHelper.EscapeIdentifier(keyParam.Name);
        var valueToken = nestedTokens[valueNested.Symbol];
        var comparer = ComparerInstance(keyParam.Nested, nestedTokens);

        sb.Append(indent).Append("private static global::System.Collections.Frozen.FrozenDictionary<")
            .Append(keyKeyword).Append(", ").Append(valueFullName)
            .Append("> ").Append(HelperName("__MapDict_", ownerToken, param.Name)).AppendLine("(");
        sb.Append(indent).AppendLine("    global::Sdp.Csv.CsvHeaderIndex headers,");
        sb.Append(indent).AppendLine("    string[] values,");
        sb.Append(indent).AppendLine("    string basePath)");
        sb.Append(indent).AppendLine("{");
        if (info.Length > 0)
        {
            EmitFixedLengthExcessColumnCheck(sb, param, indent);
            sb.Append(indent).Append("    var dict = new global::System.Collections.Generic.Dictionary<")
                .Append(keyKeyword).Append(", ").Append(valueFullName).Append(">(").Append(info.Length).Append(comparer is null ? string.Empty : ", " + comparer).AppendLine(");");

            for (var i = 0; i < info.Length; i++)
            {
                var keyVar = "__k" + i.ToString(CultureInfo.InvariantCulture);
                EmitKeyVar(sb, indent, keyVar, param.ColumnName + "[" + i.ToString(CultureInfo.InvariantCulture) + "]");
                var varName = "__v" + i.ToString(CultureInfo.InvariantCulture);
                sb.Append(indent).Append("    var ").Append(varName).Append(" = __MapNested_")
                    .Append(valueToken).Append("(headers, values, ").Append(keyVar).AppendLine(");");
                sb.Append(indent).Append("    if (!dict.TryAdd(").Append(varName).Append('.').Append(keyMemberAccess).Append(", ").Append(varName)
                    .Append(")) throw global::Sdp.Csv.CsvMapperHelper.DuplicateDictionaryKey(")
                    .Append(DuplicateValueExpression(keyParam.Type, varName + "." + keyMemberAccess, ElementFormat(keyParam))).AppendLine(", __base);");
            }
        }
        else
        {
            sb.Append(indent).Append("    var dict = new global::System.Collections.Generic.Dictionary<")
                .Append(keyKeyword).Append(", ").Append(valueFullName).Append(">(").Append(comparer).AppendLine(");");
            EmitDynamicElementLoopBegin(sb, param, indent);
            sb.Append(indent).Append("        var __v = __MapNested_")
                .Append(valueToken).AppendLine("(headers, values, __ek);");
            sb.Append(indent).Append("        if (!dict.TryAdd(__v.").Append(keyMemberAccess)
                .Append(", __v)) throw global::Sdp.Csv.CsvMapperHelper.DuplicateDictionaryKey(")
                .Append(DuplicateValueExpression(keyParam.Type, "__v." + keyMemberAccess, ElementFormat(keyParam))).AppendLine(", __base);");
            sb.Append(indent).AppendLine("    }");
        }

        sb.Append(indent).AppendLine("    return global::System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(dict);");
        sb.Append(indent).AppendLine("}");
    }

    private static void EmitSingleColumnArrayHelper(
        StringBuilder sb,
        ParameterAnalysis param,
        string indent,
        string ownerToken,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var info = param.Collection!;
        var elementKeyword = ElementTypeName(info);
        var separatorLiteral = SymbolDisplay.FormatLiteral(info.Separator!, quote: true);

        sb.Append(indent).Append("private static global::System.Collections.Immutable.ImmutableArray<")
            .Append(elementKeyword)
            .Append("> ").Append(HelperName("__MapSingleArray_", ownerToken, param.Name)).AppendLine("(");
        sb.Append(indent).AppendLine("    global::Sdp.Csv.CsvHeaderIndex headers,");
        sb.Append(indent).AppendLine("    string[] values,");
        sb.Append(indent).AppendLine("    string basePath)");
        sb.Append(indent).AppendLine("{");
        EmitKeyVar(sb, indent, "__k", param.ColumnName);
        sb.Append(indent).AppendLine("    var __cell = values[headers[__k]];");
        EmitSingleColumnSplit(sb, param, separatorLiteral, indent);

        EmitCountCheck(sb, param, "parts.Length", indent);

        sb.Append(indent).Append("    var builder = global::System.Collections.Immutable.ImmutableArray.CreateBuilder<")
            .Append(elementKeyword).AppendLine(">(parts.Length);");
        sb.Append(indent).AppendLine("    for (var i = 0; i < parts.Length; i++)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        var __raw = parts[i].Trim();");
        var conversion = EmitElementConversion(param, "__raw", "__k", ownerToken, nestedTokens);
        sb.Append(indent).Append("        builder.Add(").Append(conversion).AppendLine(");");
        sb.Append(indent).AppendLine("    }");
        sb.Append(indent).AppendLine("    return builder.MoveToImmutable();");
        sb.Append(indent).AppendLine("}");
    }

    private static void EmitSingleColumnSetHelper(
        StringBuilder sb,
        ParameterAnalysis param,
        string indent,
        string ownerToken,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var info = param.Collection!;
        var elementKeyword = ElementTypeName(info);
        var separatorLiteral = SymbolDisplay.FormatLiteral(info.Separator!, quote: true);

        sb.Append(indent).Append("private static global::System.Collections.Frozen.FrozenSet<")
            .Append(elementKeyword)
            .Append("> ").Append(HelperName("__MapSingleSet_", ownerToken, param.Name)).AppendLine("(");
        sb.Append(indent).AppendLine("    global::Sdp.Csv.CsvHeaderIndex headers,");
        sb.Append(indent).AppendLine("    string[] values,");
        sb.Append(indent).AppendLine("    string basePath)");
        sb.Append(indent).AppendLine("{");
        EmitKeyVar(sb, indent, "__k", param.ColumnName);
        sb.Append(indent).AppendLine("    var __cell = values[headers[__k]];");
        EmitSingleColumnSplit(sb, param, separatorLiteral, indent);
        sb.Append(indent).Append("    var set = new global::System.Collections.Generic.HashSet<").Append(elementKeyword).AppendLine(">(parts.Length);");
        sb.Append(indent).AppendLine("    for (var i = 0; i < parts.Length; i++)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        var __raw = parts[i].Trim();");
        var conversion = EmitElementConversion(param, "__raw", "__k", ownerToken, nestedTokens);
        sb.Append(indent).Append("        var __e = ").Append(conversion).AppendLine(";");
        sb.Append(indent).Append("        if (!set.Add(__e)) throw global::Sdp.Csv.CsvMapperHelper.DuplicateSetValue(")
            .Append(DuplicateValueExpression(info.ElementType, "__e", ElementFormat(param))).AppendLine(", __k);");
        sb.Append(indent).AppendLine("    }");

        EmitCountCheck(sb, param, "set.Count", indent);

        sb.Append(indent).AppendLine("    return global::System.Collections.Frozen.FrozenSet.ToFrozenSet(set);");
        sb.Append(indent).AppendLine("}");
    }

    private static void EmitSingleColumnSplit(
        StringBuilder sb,
        ParameterAnalysis param,
        string separatorLiteral,
        string indent)
    {
        var emptyCellMeansNullElement = TypeClassifier.IsNullable(param.Collection!.ElementType)
            && param.NullString is { Length: 0 };
        if (emptyCellMeansNullElement)
        {
            sb.Append(indent).Append("    var parts = __cell.Split(").Append(separatorLiteral).AppendLine(");");

            return;
        }

        sb.Append(indent).Append("    var parts = string.IsNullOrWhiteSpace(__cell) ? global::System.Array.Empty<string>() : __cell.Split(").Append(separatorLiteral).AppendLine(");");
    }

    private static string EmitElementConversion(
        ParameterAnalysis param,
        string rawVar,
        string columnVar,
        string ownerToken,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var info = param.Collection!;
        if (info.ElementNested is { } elementNested)
        {
            return EmitBrandingElementConversion(param, elementNested, rawVar, columnVar, nestedTokens);
        }

        var baseConversion = EmitElementBaseConversion(info, rawVar, columnVar, param, ownerToken, nestedTokens);
        var converted = WrapValidations(param, baseConversion, columnVar, ownerToken);

        if (TypeClassifier.IsNullable(info.ElementType) && param.NullString is not null)
        {
            var nullLiteral = SymbolDisplay.FormatLiteral(param.NullString, quote: true);

            return $"({rawVar} == {nullLiteral} ? {EmitElementNullCast(info)} : {converted})";
        }

        return converted;
    }

    private static string EmitBrandingElementConversion(
        ParameterAnalysis param,
        NestedRecordInfo elementNested,
        string rawVar,
        string columnVar,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        var typeFullName = elementNested.Symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var value = EmitScalarConversion(elementNested.Parameters[0], rawVar, columnVar, nestedTokens[elementNested.Symbol]);
        var converted = $"new {typeFullName}({value})";

        if (TypeClassifier.IsNullable(param.Collection!.ElementType) && param.NullString is not null)
        {
            var nullLiteral = SymbolDisplay.FormatLiteral(param.NullString, quote: true);

            return $"({rawVar} == {nullLiteral} ? ({typeFullName}?)null : {converted})";
        }

        return converted;
    }

    private static void EmitCountCheck(StringBuilder sb, ParameterAnalysis param, string countExpr, string indent)
    {
        var info = param.Collection!;
        if (info.MinLength is null || info.MaxLength is null)
        {
            return;
        }

        var minCount = info.MinLength.Value.ToString(CultureInfo.InvariantCulture);
        var maxCount = info.MaxLength.Value.ToString(CultureInfo.InvariantCulture);
        sb.Append(indent).Append("    if (").Append(countExpr).Append(" < ").Append(minCount).Append(" || ").Append(countExpr).Append(" > ").Append(maxCount).AppendLine(")");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).Append("        throw global::Sdp.Csv.CsvMapperHelper.CountOutOfRange(__k, ")
            .Append(minCount).Append(", ").Append(maxCount).Append(", ").Append(countExpr).AppendLine(");");
        sb.Append(indent).AppendLine("    }");
    }
}
