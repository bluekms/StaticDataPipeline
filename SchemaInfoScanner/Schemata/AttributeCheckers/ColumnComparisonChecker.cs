using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedPropertySchemata;
using SchemaInfoScanner.Schemata.TypedPropertySchemata.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedPropertySchemata.PrimitiveTypes.NullableTypes;
using SchemaInfoScanner.Schemata.TypedPropertySchemata.RecordTypes;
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
        PropertySchemaBase Member,
        Kind Kind,
        string? OtherPropertyName,
        PropertySchemaBase? Other);

    // 행마다 불리므로 같은 멤버 목록의 비교 선언은 한 번만 푼다.
    private static readonly ConditionalWeakTable<IReadOnlyList<PropertySchemaBase>, List<Comparison>> ComparisonsByMembers = new();

    public static void Check(IReadOnlyList<PropertySchemaBase> members, CompatibilityContext context)
    {
        foreach (var comparison in ComparisonsOf(members))
        {
            if (comparison.Other is null)
            {
                continue;
            }

            CheckRow(comparison.Member, comparison.Other, comparison.Kind, context);
        }
    }

    public static List<string> FindDeclarationDefects(IReadOnlyList<PropertySchemaBase> members)
    {
        return MemberListsOf(members)
            .SelectMany(x => ComparisonsOf(x))
            .Select(x => FindDeclarationDefect(x))
            .OfType<string>()
            .ToList();
    }

    public static List<string> FindDeclarationWarnings(IReadOnlyList<PropertySchemaBase> members)
    {
        var warnings = new List<string>();

        foreach (var siblings in MemberListsOf(members))
        {
            var comparisons = ComparisonsOf(siblings);

            for (var i = 0; i < comparisons.Count; i++)
            {
                var comparison = comparisons[i];
                var mirrorKind = MirrorOf(comparison.Kind);
                var earlier = comparisons
                    .Take(i)
                    .Where(x => x.Kind == mirrorKind)
                    .Where(x => ReferenceEquals(x.Member, comparison.Other))
                    .FirstOrDefault(x => ReferenceEquals(x.Other, comparison.Member));
                if (earlier is null)
                {
                    continue;
                }

                warnings.Add(Format(
                    Messages.Composite.ComparisonDeclaredOnBothColumns,
                    comparison.Kind.ToString(),
                    comparison.Member.PropertyName.FullName,
                    mirrorKind.ToString(),
                    earlier.Member.PropertyName.Name));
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

    private static List<IReadOnlyList<PropertySchemaBase>> MemberListsOf(IReadOnlyList<PropertySchemaBase> members)
    {
        var memberLists = new List<IReadOnlyList<PropertySchemaBase>>();
        var visitedNestedRecords = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        AddMemberLists(members, visitedNestedRecords, memberLists);

        return memberLists;
    }

    private static List<Comparison> ComparisonsOf(IReadOnlyList<PropertySchemaBase> members)
    {
        return ComparisonsByMembers.GetValue(members, static x => ResolveComparisons(x));
    }

    private static List<Comparison> ResolveComparisons(IReadOnlyList<PropertySchemaBase> members)
    {
        var comparisons = new List<Comparison>();

        foreach (var member in members)
        {
            foreach (var attribute in member.AttributeList)
            {
                var isComparison = Enum.TryParse<Kind>(attribute.Name, out var kind);
                if (!isComparison)
                {
                    continue;
                }

                var otherPropertyName = attribute.Arguments.Count > 0 ? attribute.Arguments[0].Value as string : null;
                var other = members.FirstOrDefault(x => x.PropertyName.Name == otherPropertyName);
                comparisons.Add(new Comparison(member, kind, otherPropertyName, other));
            }
        }

        return comparisons;
    }

    private static void AddMemberLists(
        IReadOnlyList<PropertySchemaBase> members,
        HashSet<INamedTypeSymbol> visitedNestedRecords,
        List<IReadOnlyList<PropertySchemaBase>> memberLists)
    {
        memberLists.Add(members);

        foreach (var member in members)
        {
            var nestedRecord = NestedRecordOf(member);
            if (nestedRecord is null)
            {
                continue;
            }

            if (!visitedNestedRecords.Add(nestedRecord.NamedTypeSymbol))
            {
                continue;
            }

            AddMemberLists(nestedRecord.MemberSchemata, visitedNestedRecords, memberLists);
        }
    }

    private static RecordPropertySchema? NestedRecordOf(PropertySchemaBase member)
    {
        var nested = member switch
        {
            RecordPropertySchema record => record,
            RecordArrayPropertySchema array => array.GenericArgumentSchema.NestedSchema,
            RecordSetPropertySchema set => set.GenericArgumentSchema.NestedSchema,
            PrimitiveKeyRecordValueMapSchema map => map.ValueSchema.NestedSchema,
            RecordKeyRecordValueMapSchema map => map.ValueGenericArgumentSchema.NestedSchema,
            _ => null,
        };

        return nested as RecordPropertySchema;
    }

    private static string? FindDeclarationDefect(Comparison comparison)
    {
        var member = comparison.Member;
        var attributeName = comparison.Kind.ToString();
        var memberName = member.PropertyName.FullName;

        if (comparison.OtherPropertyName is null)
        {
            return Format(Messages.Composite.AttributeArgumentMustNotBeNull, attributeName, memberName);
        }

        if (!IsComparable(member))
        {
            return Format(Messages.Composite.ComparisonNotApplicable, attributeName, memberName);
        }

        if (comparison.OtherPropertyName == member.PropertyName.Name)
        {
            return Format(Messages.Composite.ComparisonColumnIsSelf, attributeName, memberName);
        }

        var other = comparison.Other;
        if (other is null)
        {
            return Format(Messages.Composite.ComparisonColumnNotFound, attributeName, memberName, comparison.OtherPropertyName);
        }

        if (CollectionTypeChecker.IsSupportedCollectionType(other.NamedTypeSymbol))
        {
            return Format(Messages.Composite.ComparisonColumnNotComparable, attributeName, memberName, other.PropertyName.Name);
        }

        var memberType = UnwrapNullable(member.NamedTypeSymbol);
        var otherType = UnwrapNullable(other.NamedTypeSymbol);
        if (!SymbolEqualityComparer.Default.Equals(memberType, otherType))
        {
            return Format(Messages.Composite.ComparisonColumnTypeMismatch, attributeName, memberName, other.PropertyName.Name);
        }

        return null;
    }

    private static void CheckRow(
        PropertySchemaBase member,
        PropertySchemaBase other,
        Kind kind,
        CompatibilityContext context)
    {
        var header = context.PathPrefix + member.ColumnName;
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
        var value = ComparableValueOf(member, parsed.Value, attributeName);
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
            CellTextOf(member, parsed.Cell, value),
            parsed.Cell.Address,
            otherHeader,
            CellTextOf(other, otherParsed.Cell, otherValue),
            otherParsed.Cell.Address));
    }

    // EnumPropertySchema 는 셀의 글자(멤버 이름이나 숫자)를 그대로 기억한다. 그대로 견주면 글자 순서가 되어 로드의 enum 비교와 어긋난다.
    internal static object ComparableValueOf(PropertySchemaBase member, object parsedValue, string attributeName)
    {
        if (!IsEnum(member))
        {
            return parsedValue;
        }

        var enumType = (INamedTypeSymbol)UnwrapNullable(member.NamedTypeSymbol);
        var raw = (string)parsedValue;

        return RangeAttributeChecker.ParseEnumValueOrName(enumType, raw, attributeName);
    }

    internal static string CellTextOf(PropertySchemaBase member, CellData cell, object comparedValue)
    {
        if (!IsEnum(member))
        {
            return cell.Value;
        }

        var underlyingValue = ((Int128)comparedValue).ToString(CultureInfo.InvariantCulture);

        return CsvMapperHelper.EnumCellText(cell.Value, underlyingValue);
    }

    private static bool IsEnum(PropertySchemaBase member)
    {
        return member is EnumPropertySchema or NullableEnumPropertySchema;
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

    internal static bool IsComparable(PropertySchemaBase member)
    {
        return member
            is BytePropertySchema or NullableBytePropertySchema
            or SBytePropertySchema or NullableSBytePropertySchema
            or Int16PropertySchema or NullableInt16PropertySchema
            or UInt16PropertySchema or NullableUInt16PropertySchema
            or Int32PropertySchema or NullableInt32PropertySchema
            or UInt32PropertySchema or NullableUInt32PropertySchema
            or Int64PropertySchema or NullableInt64PropertySchema
            or UInt64PropertySchema or NullableUInt64PropertySchema
            or FloatPropertySchema or NullableFloatPropertySchema
            or DoublePropertySchema or NullableDoublePropertySchema
            or DecimalPropertySchema or NullableDecimalPropertySchema
            or CharPropertySchema or NullableCharPropertySchema
            or DateTimePropertySchema or NullableDateTimePropertySchema
            or DateTimeOffsetPropertySchema or NullableDateTimeOffsetPropertySchema
            or DateOnlyPropertySchema or NullableDateOnlyPropertySchema
            or TimeOnlyPropertySchema or NullableTimeOnlyPropertySchema
            or TimeSpanPropertySchema or NullableTimeSpanPropertySchema
            or EnumPropertySchema or NullableEnumPropertySchema;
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
