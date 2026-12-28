using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;
using SchemaInfoScanner.TypeCheckers;

namespace SchemaInfoScanner.Schemata.AttributeCheckers;

public static class IntervalChecker
{
    internal const string AttributeName = "Interval";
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
        ParameterSchemaBase? Start,
        ParameterSchemaBase? End,
        ParameterSchemaBase? GroupBy);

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
            defects.Add(MissingColumn(recordName, declaration.StartName, StartParameter));
        }

        if (declaration.End is null)
        {
            defects.Add(MissingColumn(recordName, declaration.EndName, EndParameter));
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
        if (start.ParameterName.Name == end.ParameterName.Name)
        {
            defects.Add(Format(Messages.Composite.IntervalColumnsMustDiffer, recordName, start.ParameterName.Name));

            return defects;
        }

        if (!AreBoundsSupported(start, end))
        {
            defects.Add(Format(
                Messages.Composite.IntervalColumnTypeNotSupported,
                recordName,
                start.ParameterName.Name,
                end.ParameterName.Name));
        }
        else if (declaration.EndInclusive && !declaration.AllowGap && !IsInteger(start))
        {
            defects.Add(Format(Messages.Composite.IntervalInclusiveGapRequiresInteger, recordName));
        }

        if (declaration.GroupBy is { } groupBy && !IsGroupBySupported(groupBy))
        {
            defects.Add(Format(Messages.Composite.IntervalGroupByNotSupported, recordName, groupBy.ParameterName.Name));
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
            declaration.Start,
            declaration.End,
            GroupByHeaders(declaration.GroupBy),
            declaration.EndInclusive,
            declaration.AllowGap);
    }

    // 강타입 래퍼 컬럼의 시트 헤더는 EventId 와 EventId.Value 두 꼴이 모두 된다.
    private static List<string> GroupByHeaders(ParameterSchemaBase? groupBy)
    {
        if (groupBy is null)
        {
            return [];
        }

        if (groupBy is not RecordParameterSchema record)
        {
            return [groupBy.ColumnName];
        }

        return [record.ColumnName, record.ColumnName + "." + record.ParameterSchemata[0].ColumnName];
    }

    private static Declaration? FindDeclaration(RecordSchema recordSchema)
    {
        var attribute = recordSchema.RecordAttributeList.FirstOrDefault(x => x.Name == AttributeName);
        if (attribute is null)
        {
            return null;
        }

        var positional = attribute.Arguments.Where(x => x.ArgumentName is null).ToList();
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
            FindParameter(recordSchema, startName),
            FindParameter(recordSchema, endName),
            FindParameter(recordSchema, groupByName));
    }

    private static object? NamedValue(AttributeInfo attribute, string name)
    {
        return attribute.Arguments.FirstOrDefault(x => x.ArgumentName == name)?.Value;
    }

    private static string? PositionalText(List<AttributeArgumentInfo> positional, int index)
    {
        return index < positional.Count ? positional[index].Value as string : null;
    }

    private static ParameterSchemaBase? FindParameter(RecordSchema recordSchema, string? name)
    {
        return recordSchema.ParameterSchemata.FirstOrDefault(x => x.ParameterName.Name == name);
    }

    private static bool AreBoundsSupported(ParameterSchemaBase start, ParameterSchemaBase end)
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

    private static bool IsGroupBySupported(ParameterSchemaBase groupBy)
    {
        if (groupBy is RecordParameterSchema record)
        {
            return record.IsSingleValueRecord() && !record.IsNullable();
        }

        if (CollectionTypeChecker.IsSupportedCollectionType(groupBy.NamedTypeSymbol))
        {
            return false;
        }

        return !groupBy.IsNullable() && !groupBy.ParameterName.IsNullableTypeSyntax;
    }

    private static bool IsInteger(ParameterSchemaBase parameter)
    {
        return parameter
            is ByteParameterSchema
            or SByteParameterSchema
            or Int16ParameterSchema
            or UInt16ParameterSchema
            or Int32ParameterSchema
            or UInt32ParameterSchema
            or Int64ParameterSchema
            or UInt64ParameterSchema;
    }

    private static string MissingColumn(string recordName, string? columnName, string argumentName)
    {
        if (columnName is null)
        {
            return Format(Messages.Composite.IntervalColumnNameIsNull, recordName, argumentName);
        }

        return Format(Messages.Composite.IntervalColumnNotFound, recordName, columnName);
    }

    internal static string Format(CompositeFormat format, params object?[] arguments)
    {
        return string.Format(CultureInfo.CurrentCulture, format, arguments);
    }
}
