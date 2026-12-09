using Microsoft.CodeAnalysis;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes;

public sealed record SingleColumnPrimitiveSetParameterSchema(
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

        var nestedCells = parts
            .Select(x => new CellData(cell.Address, x.Trim(), cell.Header))
            .ToArray();

        var nestedContext = CompatibilityContext.CreateCollectKey(context.MetadataCatalogs, nestedCells);
        for (var i = 0; i < parts.Length; i++)
        {
            nestedContext.BeginKeyScope();
            GenericArgumentSchema.CheckCompatibility(nestedContext);
            nestedContext.EndKeyScope();
        }

        nestedContext.ValidateNoDuplicates();
    }
}
