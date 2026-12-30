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
        var elementCells = ConsumeSingleColumnElements(context, Separator);
        foreach (var elementCell in elementCells)
        {
            var result = NullStringAttributeChecker.Check(this, elementCell.Value);
            if (result.IsNull)
            {
                continue;
            }

            var nestedCells = new[] { elementCell };
            var nestedContext = CompatibilityContext.CreateNoCollect(context.MetadataCatalogs, nestedCells, errors: context.Errors);
            GenericArgumentSchema.CheckCompatibility(nestedContext);
        }
    }
}
