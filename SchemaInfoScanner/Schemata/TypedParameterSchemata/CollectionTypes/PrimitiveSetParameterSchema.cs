using Microsoft.CodeAnalysis;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes;

public sealed record PrimitiveSetParameterSchema(
    PrimitiveTypeGenericArgumentSchema GenericArgumentSchema,
    INamedTypeSymbol NamedTypeSymbol,
    IReadOnlyList<AttributeInfo> AttributeList)
    : ParameterSchemaBase(GenericArgumentSchema.ParameterName, NamedTypeSymbol, AttributeList)
{
    protected override void OnCheckCompatibility(CompatibilityContext context)
    {
        var length = ResolveLength(context);

        var startPosition = context.Position;
        var keyContext = CompatibilityContext.CreateCollectKey(context.MetadataCatalogs, context.Cells, startPosition, errors: context.Errors);

        for (var i = 0; i < length; i++)
        {
            keyContext.BeginKeyScope();
            GenericArgumentSchema.CheckCompatibility(keyContext);
            keyContext.EndKeyScope();
        }

        keyContext.ValidateNoDuplicates();
        context.Skip(keyContext.Position - startPosition);
    }
}
