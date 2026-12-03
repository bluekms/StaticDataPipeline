using Microsoft.CodeAnalysis;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes;

public sealed record SingleColumnPrimitiveArrayParameterSchema(
    PrimitiveTypeGenericArgumentSchema GenericArgumentSchema,
    INamedTypeSymbol NamedTypeSymbol,
    IReadOnlyList<AttributeInfo> AttributeList,
    string Separator)
    : ParameterSchemaBase(GenericArgumentSchema.ParameterName, NamedTypeSymbol, AttributeList)
{
    protected override void OnCheckCompatibility(CompatibilityContext context)
    {
        var cell = context.Consume();
        var parts = string.IsNullOrWhiteSpace(cell.Value) ? Array.Empty<string>() : cell.Value.Split(Separator);

        if (TryGetAttributeValue<CountRangeAttribute, int>(out var minCount) &&
            TryGetAttributeValue<CountRangeAttribute, int>(out var maxCount, 1))
        {
            if (parts.Length < minCount || parts.Length > maxCount)
            {
                throw CellValueErrors.CountOutOfRange(cell, ColumnNameOf(cell), parts.Length, minCount, maxCount);
            }
        }

        foreach (var rawPart in parts)
        {
            var part = rawPart.Trim();
            if (string.IsNullOrWhiteSpace(part))
            {
                throw CellValueErrors.EmptyElement(cell, ColumnNameOf(cell));
            }

            var nestedCells = new[] { new CellData(cell.Address, part, cell.Header) };
            var nestedContext = CompatibilityContext.CreateNoCollect(context.MetadataCatalogs, nestedCells);

            GenericArgumentSchema.CheckCompatibility(nestedContext);
        }
    }
}
