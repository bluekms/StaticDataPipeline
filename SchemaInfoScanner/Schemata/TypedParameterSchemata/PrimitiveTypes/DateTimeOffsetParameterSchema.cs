using System.Globalization;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes;

public sealed record DateTimeOffsetParameterSchema(
    ParameterName ParameterName,
    INamedTypeSymbol NamedTypeSymbol,
    IReadOnlyList<AttributeInfo> AttributeList) :
    ParameterSchemaBase(ParameterName, NamedTypeSymbol, AttributeList)
{
    protected override void OnCheckCompatibility(CompatibilityContext context)
    {
        var cell = context.Consume();

        var format = this.GetAttributeValue<DateTimeFormatAttribute, string>();

        if (!DateTimeOffset.TryParseExact(cell.Value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
        {
            var columnName = ColumnNameOf(cell);
            throw CellValueErrors.CannotReadInFormat(cell, columnName, "DateTimeOffset", format, CellValueErrors.SampleDateTimeOffset);
        }

        if (this.HasAttribute<RangeAttribute>())
        {
            RangeAttributeChecker.Check(this, value, cell);
        }

        context.Collect(value);
    }
}
