using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes.NullableTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Csv;

namespace SchemaInfoScanner.Schemata.AttributeCheckers;

public static class ColumnComparisonChecker
{
    private enum Kind
    {
        GreaterThan,
        GreaterThanOrEqual,
        LessThan,
        LessThanOrEqual,
    }

    private sealed record Comparison(
        ParameterSchemaBase Parameter,
        Kind Kind,
        string? OtherParameterName,
        ParameterSchemaBase? Other);

    // 행마다 불리므로 같은 파라미터 목록의 비교 선언은 한 번만 푼다.
    private static readonly ConditionalWeakTable<IReadOnlyList<ParameterSchemaBase>, List<Comparison>>
        ComparisonsByParameters = new();

    public static void Check(IReadOnlyList<ParameterSchemaBase> parameters, CompatibilityContext context)
    {
        foreach (var comparison in ComparisonsOf(parameters))
        {
            if (comparison.Other is null)
            {
                continue;
            }

            try
            {
                CheckRow(comparison.Parameter, comparison.Other, comparison.Kind, context);
            }
            catch (Exception e) when (context.Errors is not null)
            {
                context.Errors.Add(e);
            }
        }
    }

    public static List<string> FindDeclarationDefects(IReadOnlyList<ParameterSchemaBase> parameters)
    {
        return ParameterListsOf(parameters)
            .SelectMany(x => ComparisonsOf(x))
            .Select(x => FindDeclarationDefect(x))
            .OfType<string>()
            .ToList();
    }

    public static List<string> FindDeclarationWarnings(IReadOnlyList<ParameterSchemaBase> parameters)
    {
        var warnings = new List<string>();

        foreach (var siblings in ParameterListsOf(parameters))
        {
            var comparisons = ComparisonsOf(siblings);

            for (var i = 0; i < comparisons.Count; i++)
            {
                var comparison = comparisons[i];
                var mirrorKind = MirrorOf(comparison.Kind);
                var earlier = comparisons
                    .Take(i)
                    .Where(x => x.Kind == mirrorKind)
                    .Where(x => ReferenceEquals(x.Parameter, comparison.Other))
                    .FirstOrDefault(x => ReferenceEquals(x.Other, comparison.Parameter));
                if (earlier is null)
                {
                    continue;
                }

                warnings.Add(Format(
                    Messages.Composite.ComparisonDeclaredOnBothColumns,
                    comparison.Kind.ToString(),
                    comparison.Parameter.ParameterName.Name,
                    mirrorKind.ToString(),
                    earlier.Parameter.ParameterName.Name,
                    comparison.Parameter.ParameterName.RecordName.FullName));
            }
        }

        return warnings;
    }

    private static Kind MirrorOf(Kind kind)
    {
        return kind switch
        {
            Kind.GreaterThan => Kind.LessThan,
            Kind.GreaterThanOrEqual => Kind.LessThanOrEqual,
            Kind.LessThan => Kind.GreaterThan,
            Kind.LessThanOrEqual => Kind.GreaterThanOrEqual,
            _ => throw new InvalidOperationException(FormattableString.Invariant(
                $"Unhandled comparison kind '{kind}'.")),
        };
    }

    private static List<IReadOnlyList<ParameterSchemaBase>> ParameterListsOf(
        IReadOnlyList<ParameterSchemaBase> parameters)
    {
        var parameterLists = new List<IReadOnlyList<ParameterSchemaBase>>();
        var visitedNestedRecords = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        AddParameterLists(parameters, visitedNestedRecords, parameterLists);

        return parameterLists;
    }

    private static List<Comparison> ComparisonsOf(IReadOnlyList<ParameterSchemaBase> parameters)
    {
        return ComparisonsByParameters.GetValue(parameters, static x => ResolveComparisons(x));
    }

    private static List<Comparison> ResolveComparisons(IReadOnlyList<ParameterSchemaBase> parameters)
    {
        var comparisons = new List<Comparison>();

        foreach (var parameter in parameters)
        {
            foreach (var attribute in parameter.AttributeList)
            {
                var isComparison = Enum.TryParse<Kind>(attribute.Name, out var kind);
                if (!isComparison)
                {
                    continue;
                }

                var otherParameterName = attribute.Arguments.Count > 0 ? attribute.Arguments[0].Value as string : null;
                var other = parameters.FirstOrDefault(x => x.ParameterName.Name == otherParameterName);
                comparisons.Add(new Comparison(parameter, kind, otherParameterName, other));
            }
        }

        return comparisons;
    }

    private static void AddParameterLists(
        IReadOnlyList<ParameterSchemaBase> parameters,
        HashSet<INamedTypeSymbol> visitedNestedRecords,
        List<IReadOnlyList<ParameterSchemaBase>> parameterLists)
    {
        parameterLists.Add(parameters);

        foreach (var parameter in parameters)
        {
            var nestedRecord = NestedRecordOf(parameter);
            if (nestedRecord is null)
            {
                continue;
            }

            if (!visitedNestedRecords.Add(nestedRecord.NamedTypeSymbol))
            {
                continue;
            }

            AddParameterLists(nestedRecord.ParameterSchemata, visitedNestedRecords, parameterLists);
        }
    }

    private static RecordParameterSchema? NestedRecordOf(ParameterSchemaBase parameter)
    {
        var nested = parameter switch
        {
            RecordParameterSchema record => record,
            RecordArrayParameterSchema array => array.GenericArgumentSchema.NestedSchema,
            RecordSetParameterSchema set => set.GenericArgumentSchema.NestedSchema,
            PrimitiveKeyRecordValueMapSchema map => map.ValueSchema.NestedSchema,
            RecordKeyRecordValueMapSchema map => map.ValueGenericArgumentSchema.NestedSchema,
            _ => null,
        };

        return nested as RecordParameterSchema;
    }

    private static string? FindDeclarationDefect(Comparison comparison)
    {
        var parameter = comparison.Parameter;
        var attributeName = comparison.Kind.ToString();
        var parameterName = parameter.ParameterName.Name;
        var recordName = parameter.ParameterName.RecordName.FullName;

        if (comparison.OtherParameterName is null)
        {
            return Format(Messages.Composite.AttributeArgumentMustNotBeNull, attributeName, parameterName, recordName);
        }

        if (!IsComparable(parameter))
        {
            return Format(Messages.Composite.ComparisonNotApplicable, attributeName, parameterName, recordName);
        }

        if (comparison.OtherParameterName == parameter.ParameterName.Name)
        {
            return Format(Messages.Composite.ComparisonColumnIsSelf, attributeName, parameterName, recordName);
        }

        var other = comparison.Other;
        if (other is null)
        {
            return Format(Messages.Composite.ComparisonColumnNotFound, attributeName, parameterName, comparison.OtherParameterName, recordName);
        }

        if (CollectionTypeChecker.IsSupportedCollectionType(other.NamedTypeSymbol))
        {
            return Format(Messages.Composite.ComparisonColumnNotComparable, attributeName, parameterName, other.ParameterName.Name, recordName);
        }

        var parameterType = UnwrapNullable(parameter.NamedTypeSymbol);
        var otherType = UnwrapNullable(other.NamedTypeSymbol);
        if (!SymbolEqualityComparer.Default.Equals(parameterType, otherType))
        {
            return Format(Messages.Composite.ComparisonColumnTypeMismatch, attributeName, parameterName, other.ParameterName.Name, recordName);
        }

        return null;
    }

    private static void CheckRow(
        ParameterSchemaBase parameter,
        ParameterSchemaBase other,
        Kind kind,
        CompatibilityContext context)
    {
        var header = context.PathPrefix + parameter.ColumnName;
        var otherHeader = context.PathPrefix + other.ColumnName;
        var parsed = FindParsedCell(context, header, kind);
        var otherParsed = FindParsedCell(context, otherHeader, kind);

        if (parsed.Value is null || otherParsed.Value is null)
        {
            return;
        }

        // 로드가 쓰는 C# 비교 연산자는 NaN 이 끼면 항상 false 라 위반으로 보지 않는다.
        if (IsNaN(parsed.Value) || IsNaN(otherParsed.Value))
        {
            return;
        }

        var attributeName = kind.ToString();
        var value = ComparableValueOf(parameter, parsed.Value, attributeName);
        var otherValue = ComparableValueOf(other, otherParsed.Value, attributeName);
        var order = Comparer.DefaultInvariant.Compare(value, otherValue);
        var isSatisfied = kind switch
        {
            Kind.GreaterThan => order > 0,
            Kind.GreaterThanOrEqual => order >= 0,
            Kind.LessThan => order < 0,
            Kind.LessThanOrEqual => order <= 0,
            _ => throw new InvalidOperationException(FormattableString.Invariant(
                $"Unhandled comparison kind '{kind}'.")),
        };
        if (isSatisfied)
        {
            return;
        }

        var format = kind switch
        {
            Kind.GreaterThan => Messages.Composite.ColumnNotGreaterThan,
            Kind.GreaterThanOrEqual => Messages.Composite.ColumnNotGreaterThanOrEqual,
            Kind.LessThan => Messages.Composite.ColumnNotLessThan,
            _ => Messages.Composite.ColumnNotLessThanOrEqual,
        };

        throw new InvalidOperationException(Format(
            format,
            header,
            CellTextOf(parameter, parsed.Cell, value),
            parsed.Cell.Address,
            otherHeader,
            CellTextOf(other, otherParsed.Cell, otherValue),
            otherParsed.Cell.Address));
    }

    // EnumParameterSchema 는 셀의 글자(멤버 이름이나 숫자)를 그대로 기억한다. 그대로 견주면 글자 순서가 되어 로드의 enum 비교와 어긋난다.
    public static object ComparableValueOf(ParameterSchemaBase parameter, object parsedValue, string attributeName)
    {
        if (!IsEnum(parameter))
        {
            return parsedValue;
        }

        var enumType = (INamedTypeSymbol)UnwrapNullable(parameter.NamedTypeSymbol);
        var raw = (string)parsedValue;

        return RangeAttributeChecker.ParseEnumValueOrName(enumType, raw, attributeName);
    }

    internal static string CellTextOf(ParameterSchemaBase parameter, CellData cell, object comparedValue)
    {
        if (!IsEnum(parameter))
        {
            return cell.Value;
        }

        var underlyingValue = ((Int128)comparedValue).ToString(CultureInfo.InvariantCulture);

        return CsvMapperHelper.EnumCellText(cell.Value, underlyingValue);
    }

    private static bool IsEnum(ParameterSchemaBase parameter)
    {
        return parameter is EnumParameterSchema or NullableEnumParameterSchema;
    }

    private static CompatibilityContext.ParsedCell FindParsedCell(
        CompatibilityContext context,
        string header,
        Kind kind)
    {
        var parsed = context.FindParsedCell(header);
        if (parsed is null)
        {
            var attributeName = kind.ToString();
            throw new InvalidOperationException(Format(Messages.Composite.ComparisonCellNotFound, header, attributeName));
        }

        return parsed;
    }

    internal static bool IsNaN(object? value)
    {
        return value switch
        {
            float single => float.IsNaN(single),
            double number => double.IsNaN(number),
            _ => false,
        };
    }

    internal static bool IsComparable(ParameterSchemaBase parameter)
    {
        return parameter
            is ByteParameterSchema or NullableByteParameterSchema
            or SByteParameterSchema or NullableSByteParameterSchema
            or Int16ParameterSchema or NullableInt16ParameterSchema
            or UInt16ParameterSchema or NullableUInt16ParameterSchema
            or Int32ParameterSchema or NullableInt32ParameterSchema
            or UInt32ParameterSchema or NullableUInt32ParameterSchema
            or Int64ParameterSchema or NullableInt64ParameterSchema
            or UInt64ParameterSchema or NullableUInt64ParameterSchema
            or FloatParameterSchema or NullableFloatParameterSchema
            or DoubleParameterSchema or NullableDoubleParameterSchema
            or DecimalParameterSchema or NullableDecimalParameterSchema
            or CharParameterSchema or NullableCharParameterSchema
            or DateTimeParameterSchema or NullableDateTimeParameterSchema
            or DateTimeOffsetParameterSchema or NullableDateTimeOffsetParameterSchema
            or DateOnlyParameterSchema or NullableDateOnlyParameterSchema
            or TimeOnlyParameterSchema or NullableTimeOnlyParameterSchema
            or TimeSpanParameterSchema or NullableTimeSpanParameterSchema
            or EnumParameterSchema or NullableEnumParameterSchema;
    }

    internal static ITypeSymbol UnwrapNullable(INamedTypeSymbol type)
    {
        if (type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return type.TypeArguments[0];
        }

        return type;
    }

    private static string Format(CompositeFormat format, params object?[] arguments)
    {
        return string.Format(CultureInfo.CurrentCulture, format, arguments);
    }
}
