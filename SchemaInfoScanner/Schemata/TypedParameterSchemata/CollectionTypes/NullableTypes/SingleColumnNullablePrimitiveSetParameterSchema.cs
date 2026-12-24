using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Schemata.AttributeCheckers;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes.NullableTypes;

public sealed record SingleColumnNullablePrimitiveSetParameterSchema(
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

        CheckElementCount(cell, parts.Length);

        var nestedCells = parts
            .Select(x => new CellData(cell.Address, x.Trim(), cell.Header))
            .ToArray();

        var nestedContext = CompatibilityContext.CreateCollectKey(context.MetadataCatalogs, nestedCells, errors: context.Errors);
        foreach (var nestedCell in nestedCells)
        {
            var result = NullStringAttributeChecker.Check(this, nestedCell.Value);
            nestedContext.BeginKeyScope();
            if (result.IsNull)
            {
                nestedContext.ConsumeNull();
            }
            else
            {
                GenericArgumentSchema.CheckCompatibility(nestedContext);
            }

            nestedContext.EndKeyScope();
        }

        nestedContext.ValidateNoDuplicates();
    }
}
