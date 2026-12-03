using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

internal static partial class CsvMapperEmitter
{
    private static string EmitConversion(
        ParameterAnalysis param,
        string? basePathVar,
        string ownerToken,
        Dictionary<INamedTypeSymbol, string> nestedTokens)
    {
        if (param.IsIgnored)
        {
            return "default!";
        }

        var keyExpr = ColumnKeyExpression(param, basePathVar);
        var valueExpr = $"values[headers[{keyExpr}]]";

        if (param.Collection is not null)
        {
            var helperPrefix = param.Collection.Kind switch
            {
                CollectionKind.ImmutableArray => "__MapArray_",
                CollectionKind.FrozenSet => "__MapSet_",
                CollectionKind.FrozenDictionary => "__MapDict_",
                CollectionKind.SingleColumnImmutableArray => "__MapSingleArray_",
                CollectionKind.SingleColumnFrozenSet => "__MapSingleSet_",
                _ => throw new InvalidOperationException(FormattableString.Invariant(
                    $"Unsupported collection kind: {param.Collection.Kind}")),
            };
            var basePathArg = basePathVar ?? "string.Empty";

            return $"{HelperName(helperPrefix, ownerToken, param.Name)}(headers, values, {basePathArg})";
        }

        if (param.Nested is { } nested)
        {
            if (param.IsNullable)
            {
                return $"{HelperName(NullableBrandingHelperPrefix, ownerToken, param.Name)}(headers, values, {keyExpr})";
            }

            return $"__MapNested_{nestedTokens[nested.Symbol]}(headers, values, {keyExpr})";
        }

        return EmitScalarConversion(param, valueExpr, keyExpr, ownerToken);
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

    // 단일 값 셀 하나의 변환식. [NullString] nullable 은 같은 셀을 두 번 읽지 않도록 __MapNullable_ 헬퍼를 경유하고,
    // 그 외에는 기본 변환(enum 이면 __MapColumn_ 호출)에 [Range]/[RegularExpression] 검증을 감싸 인라인으로 만든다.
    private static string EmitScalarConversion(ParameterAnalysis param, string valueExpr, string columnExpr, string ownerToken)
    {
        if (param.IsNullable && param.NullString is not null)
        {
            return $"{HelperName("__MapNullable_", ownerToken, param.Name)}({valueExpr}, {columnExpr})";
        }

        var baseConversion = EmitBaseConversion(param, valueExpr, columnExpr, ownerToken);

        return WrapValidations(param, baseConversion, columnExpr, ownerToken);
    }

    private static string WrapValidations(ParameterAnalysis param, string inner, string columnExpr, string ownerToken)
    {
        if (param.Range is not null)
        {
            inner = $"{HelperName("__ValidateRange_", ownerToken, param.Name)}({inner}, {columnExpr})";
        }

        if (param.RegexPattern is not null)
        {
            inner = $"{HelperName("__ValidatePattern_", ownerToken, param.Name)}({inner}, {columnExpr})";
        }

        return inner;
    }

    private static string EmitBaseConversion(ParameterAnalysis param, string valueExpr, string columnExpr, string ownerToken)
    {
        if (param.Kind == ScalarKind.Enum)
        {
            return $"{HelperName("__MapColumn_", ownerToken, param.Name)}({valueExpr}, {columnExpr})";
        }

        return EmitCellParse(param.Kind, valueExpr, columnExpr, param.DateTimeFormat, param.TimeSpanFormat);
    }

    private static string EmitCellParse(
        ScalarKind kind,
        string valueExpr,
        string columnExpr,
        string? dateTimeFormat,
        string? timeSpanFormat)
    {
        const string helper = "global::Sdp.Csv.CsvMapperHelper.";

        return kind switch
        {
            ScalarKind.String => valueExpr,
            ScalarKind.DateTime => $"{helper}ParseDateTime({valueExpr}, {FormatLiteral(dateTimeFormat!)}, {columnExpr})",
            ScalarKind.DateTimeOffset => $"{helper}ParseDateTimeOffset({valueExpr}, {FormatLiteral(dateTimeFormat!)}, {columnExpr})",
            ScalarKind.DateOnly => $"{helper}ParseDateOnly({valueExpr}, {FormatLiteral(dateTimeFormat!)}, {columnExpr})",
            ScalarKind.TimeOnly => $"{helper}ParseTimeOnly({valueExpr}, {FormatLiteral(dateTimeFormat!)}, {columnExpr})",
            ScalarKind.TimeSpan => $"{helper}ParseTimeSpan({valueExpr}, {FormatLiteral(timeSpanFormat!)}, {columnExpr})",
            ScalarKind.Unsupported or ScalarKind.Enum => valueExpr,
            _ => $"{helper}{CellParseMethod(kind)}({valueExpr}, {columnExpr})",
        };
    }

    private static string CellParseMethod(ScalarKind kind)
    {
        return kind switch
        {
            ScalarKind.Bool => "ParseBool",
            ScalarKind.Byte => "ParseByte",
            ScalarKind.SByte => "ParseSByte",
            ScalarKind.Int16 => "ParseInt16",
            ScalarKind.UInt16 => "ParseUInt16",
            ScalarKind.Int32 => "ParseInt32",
            ScalarKind.UInt32 => "ParseUInt32",
            ScalarKind.Int64 => "ParseInt64",
            ScalarKind.UInt64 => "ParseUInt64",
            ScalarKind.Single => "ParseSingle",
            ScalarKind.Double => "ParseDouble",
            ScalarKind.Decimal => "ParseDecimal",
            ScalarKind.Char => "ParseChar",
            ScalarKind.Guid => "ParseGuid",
            _ => throw new InvalidOperationException(FormattableString.Invariant(
                $"Unsupported cell parse kind: {kind}")),
        };
    }

    private static string FormatLiteral(string format)
    {
        return SymbolDisplay.FormatLiteral(format, quote: true);
    }

    private static string EmitLiteralParse(
        ScalarKind kind,
        string valueExpr,
        string? dateTimeFormat,
        string? timeSpanFormat)
    {
        return kind switch
        {
            ScalarKind.Bool => $"bool.Parse({valueExpr})",
            ScalarKind.Byte => InvariantIntegerParse("byte", valueExpr),
            ScalarKind.SByte => InvariantIntegerParse("sbyte", valueExpr),
            ScalarKind.Int16 => InvariantIntegerParse("short", valueExpr),
            ScalarKind.UInt16 => InvariantIntegerParse("ushort", valueExpr),
            ScalarKind.Int32 => InvariantIntegerParse("int", valueExpr),
            ScalarKind.UInt32 => InvariantIntegerParse("uint", valueExpr),
            ScalarKind.Int64 => InvariantIntegerParse("long", valueExpr),
            ScalarKind.UInt64 => InvariantIntegerParse("ulong", valueExpr),
            ScalarKind.Single => InvariantFloatParse("float", valueExpr),
            ScalarKind.Double => InvariantFloatParse("double", valueExpr),
            ScalarKind.Decimal => InvariantDecimalParse(valueExpr),
            ScalarKind.String => valueExpr,
            ScalarKind.Char => $"char.Parse({valueExpr})",
            ScalarKind.Guid => $"global::System.Guid.Parse({valueExpr}, global::System.Globalization.CultureInfo.InvariantCulture)",
            ScalarKind.DateTime => InvariantParseExact("global::System.DateTime", valueExpr, dateTimeFormat!),
            ScalarKind.DateTimeOffset => InvariantParseExact("global::System.DateTimeOffset", valueExpr, dateTimeFormat!),
            ScalarKind.DateOnly => InvariantParseExact("global::System.DateOnly", valueExpr, dateTimeFormat!),
            ScalarKind.TimeOnly => InvariantParseExact("global::System.TimeOnly", valueExpr, dateTimeFormat!),
            ScalarKind.TimeSpan => InvariantParseExact("global::System.TimeSpan", valueExpr, timeSpanFormat!),
            _ => valueExpr,
        };
    }

    private static void EmitNullableScalarHelper(StringBuilder sb, ParameterAnalysis param, string indent, string ownerToken)
    {
        var returnType = NullableScalarTypeName(param);
        var nullLiteral = SymbolDisplay.FormatLiteral(param.NullString!, quote: true);
        var conversion = WrapValidations(param, EmitBaseConversion(param, "value", "column", ownerToken), "column", ownerToken);

        sb.Append(indent).Append("private static ").Append(returnType).Append(' ')
            .Append(HelperName("__MapNullable_", ownerToken, param.Name)).AppendLine("(string value, string column)");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).Append("    if (value == ").Append(nullLiteral).AppendLine(")");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        return null;");
        sb.Append(indent).AppendLine("    }");
        sb.AppendLine();
        sb.Append(indent).Append("    return ").Append(conversion).AppendLine(";");
        sb.Append(indent).AppendLine("}");
    }

    private static string NullableScalarTypeName(ParameterAnalysis param)
    {
        if (param.Kind == ScalarKind.Enum)
        {
            var enumName = TypeClassifier.UnwrapNullable(param.Type).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            return enumName + "?";
        }

        return ScalarTypeKeyword(param.Kind) + "?";
    }

    private static string ScalarTypeKeyword(ScalarKind kind)
    {
        return kind switch
        {
            ScalarKind.Bool => "bool",
            ScalarKind.Byte => "byte",
            ScalarKind.SByte => "sbyte",
            ScalarKind.Int16 => "short",
            ScalarKind.UInt16 => "ushort",
            ScalarKind.Int32 => "int",
            ScalarKind.UInt32 => "uint",
            ScalarKind.Int64 => "long",
            ScalarKind.UInt64 => "ulong",
            ScalarKind.Single => "float",
            ScalarKind.Double => "double",
            ScalarKind.Decimal => "decimal",
            ScalarKind.String => "string",
            ScalarKind.Char => "char",
            ScalarKind.Guid => "global::System.Guid",
            ScalarKind.DateTime => "global::System.DateTime",
            ScalarKind.DateTimeOffset => "global::System.DateTimeOffset",
            ScalarKind.DateOnly => "global::System.DateOnly",
            ScalarKind.TimeOnly => "global::System.TimeOnly",
            ScalarKind.TimeSpan => "global::System.TimeSpan",
            _ => throw new InvalidOperationException(FormattableString.Invariant(
                $"Unsupported scalar kind: {kind}")),
        };
    }

    private static string InvariantIntegerParse(string typeKeyword, string valueExpr)
        => $"{typeKeyword}.Parse({valueExpr}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture)";

    private static string InvariantFloatParse(string typeKeyword, string valueExpr)
        => $"{typeKeyword}.Parse({valueExpr}, global::System.Globalization.NumberStyles.Float | global::System.Globalization.NumberStyles.AllowThousands, global::System.Globalization.CultureInfo.InvariantCulture)";

    private static string InvariantDecimalParse(string valueExpr)
        => $"decimal.Parse({valueExpr}, global::System.Globalization.NumberStyles.Number, global::System.Globalization.CultureInfo.InvariantCulture)";

    private static string InvariantParseExact(string typeName, string valueExpr, string format)
    {
        var formatLiteral = SymbolDisplay.FormatLiteral(format, quote: true);

        return $"{typeName}.ParseExact({valueExpr}, {formatLiteral}, global::System.Globalization.CultureInfo.InvariantCulture)";
    }
}
