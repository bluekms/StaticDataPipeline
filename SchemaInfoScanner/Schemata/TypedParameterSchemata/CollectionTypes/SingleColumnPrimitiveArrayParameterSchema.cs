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
        var elementCells = ConsumeSingleColumnElements(context, Separator);
        foreach (var elementCell in elementCells)
        {
            var nestedCells = new[] { elementCell };
            var nestedContext = CompatibilityContext.CreateNoCollect(context.MetadataCatalogs, nestedCells, errors: context.Errors);

            GenericArgumentSchema.CheckCompatibility(nestedContext);
        }
    }
}
