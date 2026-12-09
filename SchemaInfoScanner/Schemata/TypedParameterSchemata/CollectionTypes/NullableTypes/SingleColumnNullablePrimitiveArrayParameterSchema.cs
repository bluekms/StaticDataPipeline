using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Schemata.AttributeCheckers;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes.NullableTypes;

public sealed record SingleColumnNullablePrimitiveArrayParameterSchema(
    PrimitiveTypeGenericArgumentSchema GenericArgumentSchema,
    INamedTypeSymbol NamedTypeSymbol,
    IReadOnlyList<AttributeInfo> AttributeList,
    string Separator)
    : ParameterSchemaBase(GenericArgumentSchema.ParameterName, NamedTypeSymbol, AttributeList)
{
    protected override void OnCheckCompatibility(CompatibilityContext context)
    {
        var cell = context.Consume();
        var parts = string.IsNullOrWhiteSpace(cell.Value) && !EmptyCellMeansNullElement()
            ? Array.Empty<string>()
            : cell.Value.Split(Separator);

        var bounds = LengthBounds.Find(AttributeList);
        if (bounds is not null && (parts.Length < bounds.Minimum || parts.Length > bounds.Maximum))
        {
            throw CellValueErrors.CountOutOfRange(cell, ColumnNameOf(cell), parts.Length, bounds.Minimum, bounds.Maximum);
        }

        foreach (var rawPart in parts)
        {
            var part = rawPart.Trim();
            var result = NullStringAttributeChecker.Check(this, part);
            if (result.IsNull)
            {
                continue;
            }

            var nestedCells = new[] { new CellData(cell.Address, part, cell.Header) };
            var nestedContext = CompatibilityContext.CreateNoCollect(context.MetadataCatalogs, nestedCells);
            GenericArgumentSchema.CheckCompatibility(nestedContext);
        }
    }
}
