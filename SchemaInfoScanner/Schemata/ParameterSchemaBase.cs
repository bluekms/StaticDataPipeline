using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata;

public abstract record ParameterSchemaBase(
    ParameterName ParameterName,
    INamedTypeSymbol NamedTypeSymbol,
    IReadOnlyList<AttributeInfo> AttributeList)
{
    protected abstract void OnCheckCompatibility(CompatibilityContext context);

    public void CheckCompatibility(CompatibilityContext context)
    {
        OnCheckCompatibility(context);
    }

    // context 가 오류를 모으면 던지지 않고 모은다. 다음 파라미터를 이어서 검사하도록 위치를 이 파라미터의 마지막 셀 다음으로 옮긴다.
    public void CheckCompatibilityOrCollect(CompatibilityContext context)
    {
        var startPosition = context.Position;
        var path = context.PathPrefix;
        try
        {
            OnCheckCompatibility(context);
        }
        catch (Exception e) when (context.Errors is not null)
        {
            context.Errors.Add(e);
            context.MoveToEndOfColumn(startPosition, path + ColumnName);
            context.RestorePath(path);
        }
    }

    public override string ToString()
    {
        return ParameterName.FullName;
    }

    public virtual bool IsNullable()
    {
        return PrimitiveTypeChecker.IsNullablePrimitiveType(NamedTypeSymbol);
    }

    protected int ResolveLength(CompatibilityContext context)
    {
        var bounds = LengthBounds.Find(AttributeList);
        if (bounds is not null && !bounds.IsRangeForm)
        {
            return bounds.Maximum;
        }

        var indexedPrefix = context.PathPrefix + ColumnName + "[";
        var indices = new HashSet<int>();
        for (var offset = 0; ; offset++)
        {
            var header = context.PeekHeader(offset);
            if (header is null || !header.StartsWith(indexedPrefix, StringComparison.Ordinal))
            {
                break;
            }

            var close = header.IndexOf(']', indexedPrefix.Length);
            if (close < 0)
            {
                break;
            }

            var indexText = header.Substring(indexedPrefix.Length, close - indexedPrefix.Length);
            var isIndex = int.TryParse(indexText, NumberStyles.None, CultureInfo.InvariantCulture, out var index);
            if (!isIndex)
            {
                break;
            }

            indices.Add(index);
        }

        return indices.Count;
    }

    // 소스 제너레이터의 CsvMapperEmitter.EmitSingleColumnSplit 과 같은 규칙이어야 한다.
    protected List<CellData> ConsumeSingleColumnElements(CompatibilityContext context, string separator)
    {
        var cell = context.Consume();
        var parts = string.IsNullOrWhiteSpace(cell.Value) && !EmptyCellMeansNullElement()
            ? Array.Empty<string>()
            : cell.Value.Split(separator);

        CheckElementCount(cell, parts.Length);

        var elementCells = parts
            .Select(x => new CellData(cell.Address, x.Trim(), cell.Header))
            .ToList();

        // 이 셀이 Set 의 원소 레코드 안에 있으면 조각들을 이은 글자도 원소를 견주는 값에 들어간다.
        var joinedElements = string.Join(separator, elementCells.Select(x => x.Value));
        context.Collect(joinedElements);

        return elementCells;
    }

    private void CheckElementCount(CellData cell, int count)
    {
        var bounds = LengthBounds.Find(AttributeList);
        if (bounds is null)
        {
            return;
        }

        if (count < bounds.Minimum || count > bounds.Maximum)
        {
            throw CellValueErrors.CountOutOfRange(cell, ColumnNameOf(cell), count, bounds.Minimum, bounds.Maximum);
        }
    }

    public string ColumnName
    {
        get
        {
            TryGetAttributeValue<ColumnNameAttribute, string>(out var declaredColumnName);

            return declaredColumnName ?? ParameterName.Name;
        }
    }

    // 추출기가 넘긴 셀에는 시트의 헤더가 들어 있다. 헤더 없이 만든 셀이면 선언한 컬럼 이름을 쓴다.
    public string ColumnNameOf(CellData cell)
    {
        return cell.Header ?? ColumnName;
    }

    private bool EmptyCellMeansNullElement()
    {
        var hasNullString = TryGetAttributeValue<NullStringAttribute, string>(out var nullString);

        return hasNullString && nullString is { Length: 0 };
    }

    public bool TryGetAttributeValue<TAttribute, TValue>(
        [NotNullWhen(true)] out TValue? value,
        int attributeParameterIndex = 0)
        where TAttribute : Attribute
    {
        return AttributeAccessors.TryGetAttributeValue<TAttribute, TValue>(
            AttributeList,
            out value,
            attributeParameterIndex);
    }
}
