using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Sdp.SourceGenerator.Generators;

internal static partial class CsvMapperEmitter
{
    public const string ValidateIntervalsMethod = "__ValidateIntervals";

    private const string ListType = "global::System.Collections.Generic.List";
    private const string LoaderHelper = "global::Sdp.Manager.TableSetLoaderHelper";

    // TableFactory 는 [Interval] 이 붙은 레코드라면 선언이 잘못됐어도 이 메서드를 부르므로 본문이 없는 것도 만든다.
    private static void EmitIntervalValidation(StringBuilder sb, RecordAnalysis.Mapper analysis, string indent)
    {
        var recordName = analysis.FullyQualifiedTypeName;

        sb.AppendLine();
        sb.Append(indent).Append("internal static void ").Append(ValidateIntervalsMethod).AppendLine("(");
        sb.Append(indent).Append("    global::System.Collections.Immutable.ImmutableArray<").Append(recordName).AppendLine("> records,");
        sb.Append(indent).AppendLine("    global::Sdp.Csv.CsvSource source)");
        sb.Append(indent).AppendLine("{");

        if (analysis is not RecordAnalysis.CsvMapper { Interval: { } interval })
        {
            sb.Append(indent).AppendLine("}");

            return;
        }

        if (interval.GroupBy is { } groupBy)
        {
            EmitGroupedValidation(sb, recordName, groupBy, indent);
        }
        else
        {
            sb.Append(indent).Append("    __ValidateIntervalGroup(new ").Append(ListType).Append('<').Append(recordName)
                .AppendLine(">(records), source);");
        }

        sb.Append(indent).AppendLine("}");
        sb.AppendLine();

        EmitGroupValidation(sb, analysis.Symbol, interval, indent);
        sb.AppendLine();
        EmitBoundText(sb, recordName, "__IntervalStartText", interval.Start, indent);
        sb.AppendLine();
        EmitBoundText(sb, recordName, "__IntervalEndText", interval.End, indent);
    }

    private static void EmitGroupedValidation(StringBuilder sb, string recordName, ParameterAnalysis groupBy, string indent)
    {
        var rowsType = ListType + "<" + recordName + ">";
        var groupTypeName = groupBy.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var groupAccess = "__r." + EmitHelper.EscapeIdentifier(groupBy.Name);

        sb.Append(indent).Append("    var __groups = new global::System.Collections.Generic.Dictionary<")
            .Append(groupTypeName).Append(", ").Append(rowsType).AppendLine(">();");
        sb.Append(indent).Append("    var __groupsInOrder = new ").Append(ListType).Append('<').Append(rowsType).AppendLine(">();");
        sb.Append(indent).AppendLine("    foreach (var __r in records)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).Append("        if (!__groups.TryGetValue(").Append(groupAccess).AppendLine(", out var __group))");
        sb.Append(indent).AppendLine("        {");
        sb.Append(indent).Append("            __group = new ").Append(rowsType).AppendLine("();");
        sb.Append(indent).Append("            __groups.Add(").Append(groupAccess).AppendLine(", __group);");
        sb.Append(indent).AppendLine("            __groupsInOrder.Add(__group);");
        sb.Append(indent).AppendLine("        }");
        sb.AppendLine();
        sb.Append(indent).AppendLine("        __group.Add(__r);");
        sb.Append(indent).AppendLine("    }");
        sb.AppendLine();
        sb.Append(indent).AppendLine("    foreach (var __rows in __groupsInOrder)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        __ValidateIntervalGroup(__rows, source);");
        sb.Append(indent).AppendLine("    }");
    }

    private static void EmitGroupValidation(StringBuilder sb, INamedTypeSymbol recordSymbol, IntervalInfo interval, string indent)
    {
        var recordName = recordSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var start = EmitHelper.EscapeIdentifier(interval.Start.Name);
        var end = EmitHelper.EscapeIdentifier(interval.End.Name);
        var isEndNullable = interval.End.IsNullable;
        var startColumn = SymbolDisplay.FormatLiteral(interval.Start.ColumnName, quote: true);
        var endColumn = SymbolDisplay.FormatLiteral(interval.End.ColumnName, quote: true);
        var previousRow = RowDisplayExpression(recordSymbol, "__previous");
        var nextRow = RowDisplayExpression(recordSymbol, "__next");

        sb.Append(indent).Append("private static void __ValidateIntervalGroup(").Append(ListType).Append('<').Append(recordName)
            .AppendLine("> rows, global::Sdp.Csv.CsvSource source)");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).AppendLine("    foreach (var __r in rows)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).Append("        if (__r.").Append(start).Append(" > __r.").Append(end).AppendLine(")");
        sb.Append(indent).AppendLine("        {");
        sb.Append(indent).Append("            throw ").Append(LoaderHelper).AppendLine(".IntervalStartAfterEndError(");
        sb.Append(indent).Append("                source, ").Append(RowDisplayExpression(recordSymbol, "__r"))
            .Append(", ").Append(startColumn).Append(", __IntervalStartText(__r), ")
            .Append(endColumn).AppendLine(", __IntervalEndText(__r));");
        sb.Append(indent).AppendLine("        }");
        sb.Append(indent).AppendLine("    }");
        sb.AppendLine();

        EmitSort(sb, interval.Start, interval.End, indent + "    ");
        sb.AppendLine();

        sb.Append(indent).AppendLine("    for (var __i = 1; __i < rows.Count; __i++)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        var __previous = rows[__i - 1];");
        sb.Append(indent).AppendLine("        var __next = rows[__i];");

        var previousEnd = "__previous." + end;
        var nextStart = "__next." + start;
        var overlapOperator = interval.EndInclusive ? " <= " : " < ";
        var overlapCondition = nextStart + overlapOperator + previousEnd;
        if (isEndNullable)
        {
            // 끝이 null 인 구간은 끝없이 이어지므로 그 뒤에 시작하는 구간은 모두 겹친다.
            overlapCondition = previousEnd + " is null || " + overlapCondition;
        }

        sb.Append(indent).Append("        if (").Append(overlapCondition).AppendLine(")");
        sb.Append(indent).AppendLine("        {");
        EmitAdjacentError(sb, "IntervalOverlapError", previousRow, endColumn, nextRow, startColumn, indent + "            ");
        sb.Append(indent).AppendLine("        }");

        if (!interval.AllowGap)
        {
            var gapCondition = interval.EndInclusive
                ? nextStart + " != " + previousEnd + " + 1"
                : nextStart + " > " + previousEnd;

            sb.AppendLine();
            sb.Append(indent).Append("        if (").Append(gapCondition).AppendLine(")");
            sb.Append(indent).AppendLine("        {");
            EmitAdjacentError(sb, "IntervalGapError", previousRow, endColumn, nextRow, startColumn, indent + "            ");
            sb.Append(indent).AppendLine("        }");
        }

        sb.Append(indent).AppendLine("    }");
        sb.Append(indent).AppendLine("}");
    }

    // 시작이 같은 행의 순서가 실행마다 달라지지 않도록 끝으로 한 번 더 견준다. 끝이 null 인 행이 가장 뒤다.
    private static void EmitSort(
        StringBuilder sb,
        ParameterAnalysis startBound,
        ParameterAnalysis endBound,
        string indent)
    {
        var end = EmitHelper.EscapeIdentifier(endBound.Name);
        var isEndNullable = endBound.IsNullable;
        var startOfA = SortKeyExpression(startBound, "__a");
        var startOfB = SortKeyExpression(startBound, "__b");
        var endOfA = SortKeyExpression(endBound, "__a");
        var endOfB = SortKeyExpression(endBound, "__b");

        sb.Append(indent).AppendLine("rows.Sort(static (__a, __b) =>");
        sb.Append(indent).AppendLine("{");
        sb.Append(indent).Append("    var __order = ").Append(startOfA).Append(".CompareTo(").Append(startOfB).AppendLine(");");
        sb.Append(indent).AppendLine("    if (__order != 0)");
        sb.Append(indent).AppendLine("    {");
        sb.Append(indent).AppendLine("        return __order;");
        sb.Append(indent).AppendLine("    }");
        sb.AppendLine();

        if (isEndNullable)
        {
            sb.Append(indent).Append("    if (__a.").Append(end).AppendLine(" is null)");
            sb.Append(indent).AppendLine("    {");
            sb.Append(indent).Append("        return __b.").Append(end).AppendLine(" is null ? 0 : 1;");
            sb.Append(indent).AppendLine("    }");
            sb.AppendLine();
            sb.Append(indent).Append("    if (__b.").Append(end).AppendLine(" is null)");
            sb.Append(indent).AppendLine("    {");
            sb.Append(indent).AppendLine("        return -1;");
            sb.Append(indent).AppendLine("    }");
            sb.AppendLine();
        }

        sb.Append(indent).Append("    return ").Append(endOfA).Append(".CompareTo(").Append(endOfB).AppendLine(");");
        sb.Append(indent).AppendLine("});");
    }

    // enum 의 CompareTo 는 값을 박싱하므로 기반 정수 타입으로 캐스팅해 견준다.
    private static string SortKeyExpression(ParameterAnalysis bound, string instanceVariable)
    {
        var access = instanceVariable + "." + EmitHelper.EscapeIdentifier(bound.Name) + (bound.IsNullable ? ".Value" : string.Empty);
        if (bound.Kind != ScalarKind.Enum)
        {
            return access;
        }

        return "((" + EnumUnderlyingTypeName(bound) + ")" + access + ")";
    }

    private static string EnumUnderlyingTypeName(ParameterAnalysis bound)
    {
        var enumType = (INamedTypeSymbol)TypeClassifier.UnwrapNullable(bound.Type);

        return enumType.EnumUnderlyingType!.ToDisplayString();
    }

    private static void EmitAdjacentError(
        StringBuilder sb,
        string errorMethod,
        string previousRow,
        string endColumn,
        string nextRow,
        string startColumn,
        string indent)
    {
        sb.Append(indent).Append("throw ").Append(LoaderHelper).Append('.').Append(errorMethod).AppendLine("(");
        sb.Append(indent).Append("    source, ").Append(previousRow).Append(", ").Append(endColumn).Append(", __IntervalEndText(__previous), ")
            .Append(nextRow).Append(", ").Append(startColumn).AppendLine(", __IntervalStartText(__next));");
    }

    private static void EmitBoundText(StringBuilder sb, string recordName, string methodName, ParameterAnalysis bound, string indent)
    {
        var access = "__r." + EmitHelper.EscapeIdentifier(bound.Name);
        var returnType = bound.IsNullable ? "string?" : "string";

        sb.Append(indent).Append("private static ").Append(returnType).Append(' ').Append(methodName).Append('(').Append(recordName).AppendLine(" __r)");
        sb.Append(indent).AppendLine("{");

        if (bound.IsNullable)
        {
            sb.Append(indent).Append("    if (").Append(access).AppendLine(" is null)");
            sb.Append(indent).AppendLine("    {");
            sb.Append(indent).AppendLine("        return null;");
            sb.Append(indent).AppendLine("    }");
            sb.AppendLine();
            access += ".Value";
        }

        sb.Append(indent).Append("    return ").Append(BoundValueText(bound, access)).AppendLine(";");
        sb.Append(indent).AppendLine("}");
    }

    private static string BoundValueText(ParameterAnalysis bound, string access)
    {
        if (bound.Kind == ScalarKind.Enum)
        {
            var number = "(" + EnumUnderlyingTypeName(bound) + ")" + access;

            return "global::System.FormattableString.Invariant($\"{" + access + "}={" + number + "}\")";
        }

        var format = bound.DateTimeFormat ?? bound.TimeSpanFormat;
        if (format is null)
        {
            return "global::System.FormattableString.Invariant($\"{" + access + "}\")";
        }

        return access + ".ToString(" + SymbolDisplay.FormatLiteral(format, quote: true)
            + ", global::System.Globalization.CultureInfo.InvariantCulture)";
    }

    private static string RowDisplayExpression(INamedTypeSymbol recordSymbol, string instanceVariable)
    {
        var keyClause = FkEmitContext.BuildKeyClause(recordSymbol, instanceVariable);
        if (keyClause.Length == 0)
        {
            return SymbolDisplay.FormatLiteral(recordSymbol.Name, quote: true);
        }

        return "global::System.FormattableString.Invariant($\"" + recordSymbol.Name + keyClause + "\")";
    }
}
