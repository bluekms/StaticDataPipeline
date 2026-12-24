using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Schemata.AttributeCheckers;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes.NullableTypes;

public sealed record NullablePrimitiveSetParameterSchema(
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
            var result = NullStringAttributeChecker.Check(this, keyContext.Current.Value);
            keyContext.BeginKeyScope();
            if (result.IsNull)
            {
                keyContext.ConsumeNull();
            }
            else
            {
                GenericArgumentSchema.CheckCompatibility(keyContext);
            }

            keyContext.EndKeyScope();
        }

        keyContext.ValidateNoDuplicates();
        context.Skip(keyContext.Position - startPosition);
    }
}
