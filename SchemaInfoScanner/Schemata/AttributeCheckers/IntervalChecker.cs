using System.Collections;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedPropertySchemata;
using SchemaInfoScanner.Schemata.TypedPropertySchemata.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedPropertySchemata.RecordTypes;
using SchemaInfoScanner.TypeCheckers;

namespace SchemaInfoScanner.Schemata.AttributeCheckers;

public static class IntervalChecker
{
    private const string AttributeName = "Interval";
    private const string StartParameter = "startColumnName";
    private const string EndParameter = "endColumnName";
    private const string GroupByProperty = "GroupBy";
    private const string EndInclusiveProperty = "EndInclusive";
    private const string AllowGapProperty = "AllowGap";

    private sealed record Declaration(
        string? StartName,
        string? EndName,
        string? GroupByName,
        bool EndInclusive,
        bool AllowGap,
        PropertySchemaBase? Start,
        PropertySchemaBase? End,
        PropertySchemaBase? GroupBy);

    public static List<string> FindDeclarationDefects(RecordSchema recordSchema)
    {
        var defects = new List<string>();
        var declaration = FindDeclaration(recordSchema);
        if (declaration is null)
        {
            return defects;
        }

        var recordName = recordSchema.RecordName.FullName;

        if (declaration.Start is null)
        {
            defects.Add(Format(Messages.Composite.IntervalColumnNotFound, recordName, declaration.StartName ?? "null"));
        }

        if (declaration.End is null)
        {
            defects.Add(Format(Messages.Composite.IntervalColumnNotFound, recordName, declaration.EndName ?? "null"));
        }

        if (declaration.GroupByName is not null && declaration.GroupBy is null)
        {
            defects.Add(Format(Messages.Composite.IntervalColumnNotFound, recordName, declaration.GroupByName));
        }

        if (declaration.Start is null || declaration.End is null || defects.Count > 0)
        {
            return defects;
        }

        var start = declaration.Start;
        var end = declaration.End;
        if (start.PropertyName.Name == end.PropertyName.Name)
        {
            defects.Add(Format(Messages.Composite.IntervalColumnsMustDiffer, recordName, start.PropertyName.Name));

            return defects;
        }

        if (!AreBoundsSupported(start, end))
        {
            defects.Add(Format(
                Messages.Composite.IntervalColumnTypeNotSupported,
                recordName,
                start.PropertyName.Name,
                end.PropertyName.Name));
        }
        else if (declaration.EndInclusive && !declaration.AllowGap && !IsInteger(start))
        {
            defects.Add(Format(Messages.Composite.IntervalInclusiveGapRequiresInteger, recordName));
        }

        if (declaration.GroupBy is { } groupBy && !IsGroupBySupported(groupBy))
        {
            defects.Add(Format(Messages.Composite.IntervalGroupByNotSupported, recordName, groupBy.PropertyName.Name));
        }

        return defects;
    }

    public static IntervalRows? CreateRows(RecordSchema recordSchema)
    {
        var declaration = FindDeclaration(recordSchema);
        if (declaration?.Start is null || declaration.End is null)
        {
            return null;
        }

        if (declaration.GroupByName is not null && declaration.GroupBy is null)
        {
            return null;
        }

        return new IntervalRows(
            declaration.Start.ColumnName,
            declaration.End.ColumnName,
            declaration.GroupBy?.ColumnName,
            declaration.EndInclusive,
            declaration.AllowGap);
    }

    private static Declaration? FindDeclaration(RecordSchema recordSchema)
    {
        var attribute = recordSchema.RecordAttributeList.FirstOrDefault(x => x.Name == AttributeName);
        if (attribute is null)
        {
            return null;
        }

        var positional = attribute.Arguments.Where(x => x.ParameterName is null).ToList();
        var startName = NamedValue(attribute, StartParameter) as string ?? PositionalText(positional, 0);
        var endName = NamedValue(attribute, EndParameter) as string ?? PositionalText(positional, 1);
        var groupByName = NamedValue(attribute, GroupByProperty) as string;
        var endInclusive = NamedValue(attribute, EndInclusiveProperty) is true;
        var allowGap = NamedValue(attribute, AllowGapProperty) is not false;

        return new Declaration(
            startName,
            endName,
            groupByName,
            endInclusive,
            allowGap,
            FindMember(recordSchema, startName),
            FindMember(recordSchema, endName),
            FindMember(recordSchema, groupByName));
    }

    private static object? NamedValue(AttributeInfo attribute, string name)
    {
        return attribute.Arguments.FirstOrDefault(x => x.ParameterName == name)?.Value;
    }

    private static string? PositionalText(List<AttributeArgumentInfo> positional, int index)
    {
        return index < positional.Count ? positional[index].Value as string : null;
    }

    private static PropertySchemaBase? FindMember(RecordSchema recordSchema, string? name)
    {
        return recordSchema.PropertySchemata.FirstOrDefault(x => x.PropertyName.Name == name);
    }

    private static bool AreBoundsSupported(PropertySchemaBase start, PropertySchemaBase end)
    {
        if (!ColumnComparisonChecker.IsComparable(start) || !ColumnComparisonChecker.IsComparable(end))
        {
            return false;
        }

        if (start.IsNullable())
        {
            return false;
        }

        var endType = ColumnComparisonChecker.UnwrapNullable(end.NamedTypeSymbol);

        return SymbolEqualityComparer.Default.Equals(start.NamedTypeSymbol, endType);
    }

    private static bool IsGroupBySupported(PropertySchemaBase groupBy)
    {
        if (groupBy is RecordPropertySchema)
        {
            return false;
        }

        if (CollectionTypeChecker.IsSupportedCollectionType(groupBy.NamedTypeSymbol))
        {
            return false;
        }

        return !groupBy.IsNullable() && !groupBy.PropertyName.IsNullableTypeSyntax;
    }

    private static bool IsInteger(PropertySchemaBase member)
    {
        return member
            is BytePropertySchema
            or SBytePropertySchema
            or Int16PropertySchema
            or UInt16PropertySchema
            or Int32PropertySchema
            or UInt32PropertySchema
            or Int64PropertySchema
            or UInt64PropertySchema;
    }

    private static string Format(CompositeFormat format, params object?[] arguments)
    {
        return string.Format(CultureInfo.CurrentCulture, format, arguments);
    }

    public sealed class IntervalRows
    {
        private sealed record Row(CompatibilityContext.ParsedCell Start, CompatibilityContext.ParsedCell End);

        private readonly string startHeader;
        private readonly string endHeader;
        private readonly string? groupByHeader;
        private readonly bool endInclusive;
        private readonly bool allowGap;
        private readonly Dictionary<object, List<Row>> rowsByGroup = new();
        private readonly List<List<Row>> groupsInOrder = new();

        internal IntervalRows(string startHeader, string endHeader, string? groupByHeader, bool endInclusive, bool allowGap)
        {
            this.startHeader = startHeader;
            this.endHeader = endHeader;
            this.groupByHeader = groupByHeader;
            this.endInclusive = endInclusive;
            this.allowGap = allowGap;
        }

        public void Add(CompatibilityContext context)
        {
            var row = new Row(FindCell(context, startHeader), FindCell(context, endHeader));
            var groupKey = groupByHeader is null ? string.Empty : FindCell(context, groupByHeader).Value ?? string.Empty;

            var hasGroup = rowsByGroup.TryGetValue(groupKey, out var rows);
            if (!hasGroup)
            {
                rows = new List<Row>();
                rowsByGroup.Add(groupKey, rows);
                groupsInOrder.Add(rows);
            }

            rows!.Add(row);
        }

        public void Check()
        {
            foreach (var rows in groupsInOrder)
            {
                CheckGroup(rows);
            }
        }

        private void CheckGroup(List<Row> rows)
        {
            foreach (var row in rows)
            {
                if (IsOrdered(row.Start, row.End) && Compare(row.Start.Value, row.End.Value) > 0)
                {
                    throw Error(Messages.Composite.IntervalStartAfterEnd, startHeader, row.Start, endHeader, row.End);
                }
            }

            rows.Sort(CompareRows);

            for (var i = 1; i < rows.Count; i++)
            {
                var previous = rows[i - 1];
                var next = rows[i];

                if (previous.End.Value is null)
                {
                    throw new InvalidOperationException(Format(
                        Messages.Composite.IntervalOverlapAfterOpenEnd,
                        endHeader,
                        previous.End.Cell.Address,
                        startHeader,
                        next.Start.Cell.Value,
                        next.Start.Cell.Address));
                }

                if (!IsOrdered(previous.End, next.Start))
                {
                    continue;
                }

                var order = Compare(next.Start.Value, previous.End.Value);
                var isOverlapping = endInclusive ? order <= 0 : order < 0;
                if (isOverlapping)
                {
                    throw Error(Messages.Composite.IntervalOverlap, endHeader, previous.End, startHeader, next.Start);
                }

                if (!allowGap && HasGap(previous.End.Value!, next.Start.Value!, order))
                {
                    throw Error(Messages.Composite.IntervalGap, endHeader, previous.End, startHeader, next.Start);
                }
            }
        }

        private bool HasGap(object previousEnd, object nextStart, int order)
        {
            if (!endInclusive)
            {
                return order > 0;
            }

            var distance = Convert.ToDecimal(nextStart, CultureInfo.InvariantCulture)
                - Convert.ToDecimal(previousEnd, CultureInfo.InvariantCulture);

            return distance != 1;
        }

        // 시작이 같은 행의 순서가 실행마다 달라지지 않도록 끝으로 한 번 더 견준다. 끝이 비어 있는 행이 가장 뒤다.
        private static int CompareRows(Row a, Row b)
        {
            var order = Compare(a.Start.Value, b.Start.Value);
            if (order != 0)
            {
                return order;
            }

            if (a.End.Value is null)
            {
                return b.End.Value is null ? 0 : 1;
            }

            if (b.End.Value is null)
            {
                return -1;
            }

            return Compare(a.End.Value, b.End.Value);
        }

        // 로드가 쓰는 C# 비교 연산자는 null 이나 NaN 이 끼면 항상 false 라 위반으로 보지 않는다.
        private static bool IsOrdered(CompatibilityContext.ParsedCell a, CompatibilityContext.ParsedCell b)
        {
            if (a.Value is null || b.Value is null)
            {
                return false;
            }

            return !ColumnComparisonChecker.IsNaN(a.Value) && !ColumnComparisonChecker.IsNaN(b.Value);
        }

        private static int Compare(object? a, object? b)
        {
            return Comparer.DefaultInvariant.Compare(a, b);
        }

        private static CompatibilityContext.ParsedCell FindCell(CompatibilityContext context, string header)
        {
            var parsed = context.FindParsedCell(header);
            if (parsed is null)
            {
                throw new InvalidOperationException(Format(Messages.Composite.IntervalCellNotFound, header));
            }

            return parsed;
        }

        private static InvalidOperationException Error(
            CompositeFormat format,
            string firstHeader,
            CompatibilityContext.ParsedCell first,
            string secondHeader,
            CompatibilityContext.ParsedCell second)
        {
            return new InvalidOperationException(Format(
                format,
                firstHeader,
                first.Cell.Value,
                first.Cell.Address,
                secondHeader,
                second.Cell.Value,
                second.Cell.Address));
        }
    }
}
