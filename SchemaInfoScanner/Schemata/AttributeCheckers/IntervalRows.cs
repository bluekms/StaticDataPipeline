using System.Collections;
using System.Globalization;
using System.Text;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;

namespace SchemaInfoScanner.Schemata.AttributeCheckers;

public sealed class IntervalRows
{
    private sealed record Row(CompatibilityContext.ParsedCell Start, CompatibilityContext.ParsedCell End);

    private readonly ParameterSchemaBase start;
    private readonly ParameterSchemaBase end;
    private readonly string startHeader;
    private readonly string endHeader;
    private readonly List<string> groupByHeaders;
    private readonly bool endInclusive;
    private readonly bool allowGap;
    private readonly Dictionary<object, List<Row>> rowsByGroup = new();
    private readonly List<List<Row>> groupsInOrder = new();

    internal IntervalRows(
        ParameterSchemaBase start,
        ParameterSchemaBase end,
        List<string> groupByHeaders,
        bool endInclusive,
        bool allowGap)
    {
        this.start = start;
        this.end = end;
        startHeader = start.ColumnName;
        endHeader = end.ColumnName;
        this.groupByHeaders = groupByHeaders;
        this.endInclusive = endInclusive;
        this.allowGap = allowGap;
    }

    public void Add(CompatibilityContext context)
    {
        var row = new Row(FindBound(context, start), FindBound(context, end));
        var groupKey = groupByHeaders.Count == 0 ? string.Empty : FindGroupCell(context).Value ?? string.Empty;

        var hasGroup = rowsByGroup.TryGetValue(groupKey, out var rows);
        if (!hasGroup)
        {
            rows = new List<Row>();
            rowsByGroup.Add(groupKey, rows);
            groupsInOrder.Add(rows);
        }

        rows!.Add(row);
    }

    // errors 를 주면 던지지 않고 모은 뒤 다음 구간을 이어서 검사한다.
    public void Check(List<Exception>? errors = null)
    {
        foreach (var rows in groupsInOrder)
        {
            CheckGroup(rows, errors);
        }
    }

    private static void Report(List<Exception>? errors, Exception error)
    {
        if (errors is null)
        {
            throw error;
        }

        errors.Add(error);
    }

    private void CheckGroup(List<Row> rows, List<Exception>? errors)
    {
        var hasStartAfterEnd = false;
        foreach (var row in rows)
        {
            if (IsOrdered(row.Start, row.End) && Compare(row.Start.Value, row.End.Value) > 0)
            {
                hasStartAfterEnd = true;
                Report(errors, Error(
                    Messages.Composite.IntervalStartAfterEnd,
                    startHeader,
                    StartText(row.Start),
                    row.Start.Cell.Address,
                    endHeader,
                    EndText(row.End),
                    row.End.Cell.Address));
            }
        }

        // 시작이 끝보다 뒤인 행을 둔 채 이웃한 구간을 견주면 그 행 때문에 생긴 겹침과 틈까지 알리게 된다.
        if (hasStartAfterEnd)
        {
            return;
        }

        rows.Sort(CompareRows);

        for (var i = 1; i < rows.Count; i++)
        {
            var previous = rows[i - 1];
            var next = rows[i];

            if (previous.End.Value is null)
            {
                Report(errors, new InvalidOperationException(IntervalChecker.Format(
                    Messages.Composite.IntervalOverlapAfterOpenEnd,
                    endHeader,
                    previous.End.Cell.Address,
                    startHeader,
                    next.Start.Cell.Value,
                    next.Start.Cell.Address)));

                continue;
            }

            if (!IsOrdered(previous.End, next.Start))
            {
                continue;
            }

            var order = Compare(next.Start.Value, previous.End.Value);
            var isOverlapping = endInclusive ? order <= 0 : order < 0;
            if (isOverlapping)
            {
                Report(errors, AdjacentError(Messages.Composite.IntervalOverlap, previous, next));

                continue;
            }

            if (!allowGap && HasGap(previous.End.Value!, next.Start.Value!, order))
            {
                Report(errors, AdjacentError(Messages.Composite.IntervalGap, previous, next));
            }
        }
    }

    private InvalidOperationException AdjacentError(CompositeFormat format, Row previous, Row next)
    {
        return Error(
            format,
            endHeader,
            EndText(previous.End),
            previous.End.Cell.Address,
            startHeader,
            StartText(next.Start),
            next.Start.Cell.Address);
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
            throw new InvalidOperationException(IntervalChecker.Format(Messages.Composite.IntervalCellNotFound, header));
        }

        return parsed;
    }

    // enum 셀은 글자로 기억되므로 두 컬럼 비교와 같은 변환을 거쳐야 로드와 판정이 같다.
    private static CompatibilityContext.ParsedCell FindBound(
        CompatibilityContext context,
        ParameterSchemaBase bound)
    {
        var parsed = FindCell(context, bound.ColumnName);
        if (parsed.Value is null)
        {
            return parsed;
        }

        return parsed with { Value = ColumnComparisonChecker.ComparableValueOf(bound, parsed.Value, IntervalChecker.AttributeName) };
    }

    private CompatibilityContext.ParsedCell FindGroupCell(CompatibilityContext context)
    {
        foreach (var header in groupByHeaders)
        {
            var parsed = context.FindParsedCell(header);
            if (parsed is not null)
            {
                return parsed;
            }
        }

        throw new InvalidOperationException(IntervalChecker.Format(Messages.Composite.IntervalCellNotFound, groupByHeaders[0]));
    }

    private string StartText(CompatibilityContext.ParsedCell cell)
    {
        return BoundText(start, cell);
    }

    private string EndText(CompatibilityContext.ParsedCell cell)
    {
        return BoundText(end, cell);
    }

    private static string BoundText(ParameterSchemaBase bound, CompatibilityContext.ParsedCell cell)
    {
        return cell.Value is null ? cell.Cell.Value : ColumnComparisonChecker.CellTextOf(bound, cell.Cell, cell.Value);
    }

    private static InvalidOperationException Error(
        CompositeFormat format,
        string firstHeader,
        string firstText,
        string firstAddress,
        string secondHeader,
        string secondText,
        string secondAddress)
    {
        return new InvalidOperationException(IntervalChecker.Format(
            format,
            firstHeader,
            firstText,
            firstAddress,
            secondHeader,
            secondText,
            secondAddress));
    }
}
