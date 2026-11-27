using System.Collections;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedPropertySchemata;
using SchemaInfoScanner.Schemata.TypedPropertySchemata.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedPropertySchemata.PrimitiveTypes.NullableTypes;
using SchemaInfoScanner.Schemata.TypedPropertySchemata.RecordTypes;
using Sdp.Attributes;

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

    private sealed record Comparison(Kind Kind, string OtherPropertyName);

    public static void Check(IReadOnlyList<PropertySchemaBase> members, CompatibilityContext context)
    {
        foreach (var member in members)
        {
            foreach (var comparison in FindComparisons(member))
            {
                var other = members.FirstOrDefault(x => x.PropertyName.Name == comparison.OtherPropertyName);
                if (other is null)
                {
                    continue;
                }

                CheckRow(member, other, comparison.Kind, context);
            }
        }
    }

    public static List<string> FindDeclarationDefects(IReadOnlyList<PropertySchemaBase> members)
    {
        var defects = new List<string>();
        AddDeclarationDefects(members, defects);

        return defects;
    }

    private static void AddDeclarationDefects(IReadOnlyList<PropertySchemaBase> members, List<string> defects)
    {
        foreach (var member in members)
        {
            foreach (var comparison in FindComparisons(member))
            {
                var defect = FindDeclarationDefect(member, comparison, members);
                if (defect is not null)
                {
                    defects.Add(defect);
                }
            }

            var nestedMembers = NestedMembersOf(member);
            if (nestedMembers is not null)
            {
                AddDeclarationDefects(nestedMembers, defects);
            }
        }
    }

    private static IReadOnlyList<PropertySchemaBase>? NestedMembersOf(PropertySchemaBase member)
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

        return (nested as RecordPropertySchema)?.MemberSchemata;
    }

    private static string? FindDeclarationDefect(
        PropertySchemaBase member,
        Comparison comparison,
        IReadOnlyList<PropertySchemaBase> members)
    {
        var attributeName = comparison.Kind.ToString();
        var memberName = member.PropertyName.FullName;

        if (!IsComparable(member))
        {
            return Format(Messages.Composite.ComparisonNotApplicable, attributeName, memberName);
        }

        if (comparison.OtherPropertyName == member.PropertyName.Name)
        {
            return Format(Messages.Composite.ComparisonColumnIsSelf, attributeName, memberName);
        }

        var other = members.FirstOrDefault(x => x.PropertyName.Name == comparison.OtherPropertyName);
        if (other is null)
        {
            return Format(Messages.Composite.ComparisonColumnNotFound, attributeName, memberName, comparison.OtherPropertyName);
        }

        if (IsCollection(other))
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
        var header = context.PathPrefix + ColumnNameOf(member);
        var otherHeader = context.PathPrefix + ColumnNameOf(other);

        var hasValue = context.TryGetParsedCell(header, out var parsed);
        var hasOtherValue = context.TryGetParsedCell(otherHeader, out var otherParsed);
        if (!hasValue || !hasOtherValue)
        {
            return;
        }

        if (parsed!.Value is null || otherParsed!.Value is null)
        {
            return;
        }

        var order = Comparer.DefaultInvariant.Compare(parsed.Value, otherParsed.Value);
        var isSatisfied = kind switch
        {
            Kind.GreaterThan => order > 0,
            Kind.GreaterThanOrEqual => order >= 0,
            Kind.LessThan => order < 0,
            Kind.LessThanOrEqual => order <= 0,
            _ => throw new InvalidOperationException(FormattableString.Invariant($"Unhandled comparison kind '{kind}'.")),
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

        throw new InvalidOperationException(string.Format(
            CultureInfo.CurrentCulture,
            format,
            header,
            parsed.Cell.Value,
            parsed.Cell.Address,
            otherHeader,
            otherParsed.Cell.Value,
            otherParsed.Cell.Address));
    }

    private static List<Comparison> FindComparisons(PropertySchemaBase member)
    {
        var comparisons = new List<Comparison>();

        foreach (var attribute in member.AttributeList)
        {
            var isComparison = Enum.TryParse<Kind>(attribute.Name, out var kind);
            if (!isComparison)
            {
                continue;
            }

            if (attribute.Arguments.Count == 0 || attribute.Arguments[0].Value is not string otherPropertyName)
            {
                continue;
            }

            comparisons.Add(new Comparison(kind, otherPropertyName));
        }

        return comparisons;
    }

    private static string ColumnNameOf(PropertySchemaBase member)
    {
        var hasColumnName = member.TryGetAttributeValue<ColumnNameAttribute, string>(out var columnName);

        return hasColumnName ? columnName! : member.PropertyName.Name;
    }

    private static bool IsComparable(PropertySchemaBase member)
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
            or TimeSpanPropertySchema or NullableTimeSpanPropertySchema;
    }

    private static bool IsCollection(PropertySchemaBase member)
    {
        var schemaNamespace = member.GetType().Namespace ?? string.Empty;
        if (schemaNamespace.Contains(".CollectionTypes", StringComparison.Ordinal))
        {
            return true;
        }

        return member
            is RecordArrayPropertySchema
            or RecordSetPropertySchema
            or PrimitiveKeyRecordValueMapSchema
            or RecordKeyRecordValueMapSchema;
    }

    private static ITypeSymbol UnwrapNullable(INamedTypeSymbol type)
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
