using Microsoft.CodeAnalysis;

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

        var bounds = LengthBounds.Find(AttributeList);
        if (bounds is not null && (parts.Length < bounds.Minimum || parts.Length > bounds.Maximum))
        {
            throw CellValueErrors.CountOutOfRange(cell, ColumnNameOf(cell), parts.Length, bounds.Minimum, bounds.Maximum);
        }

        foreach (var part in parts)
        {
            var nestedCells = new[] { new CellData(cell.Address, part.Trim(), cell.Header) };
            var nestedContext = CompatibilityContext.CreateNoCollect(context.MetadataCatalogs, nestedCells);

            GenericArgumentSchema.CheckCompatibility(nestedContext);
        }
    }
}
