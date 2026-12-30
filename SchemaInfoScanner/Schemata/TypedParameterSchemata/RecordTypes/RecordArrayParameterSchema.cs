using Microsoft.CodeAnalysis;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

public sealed record RecordArrayParameterSchema(
    RecordTypeGenericArgumentSchema GenericArgumentSchema,
    INamedTypeSymbol NamedTypeSymbol,
    IReadOnlyList<AttributeInfo> AttributeList)
    : ParameterSchemaBase(GenericArgumentSchema.ParameterName, NamedTypeSymbol, AttributeList)
{
    protected override void OnCheckCompatibility(CompatibilityContext context)
    {
        if (TryGetAttributeValue<SingleColumnCollectionAttribute, string>(out var separator))
        {
            CheckSingleColumn(context, separator);

            return;
        }

        var length = ResolveLength(context);

        for (var i = 0; i < length; i++)
        {
            var previousPath = context.EnterPath(FormattableString.Invariant($"{ColumnName}[{i}]."));
            GenericArgumentSchema.CheckCompatibility(context);
            context.RestorePath(previousPath);
        }
    }

    private void CheckSingleColumn(CompatibilityContext context, string separator)
    {
        var elementCells = ConsumeSingleColumnElements(context, separator);
        foreach (var elementCell in elementCells)
        {
            var nestedCells = new[] { elementCell };
            var nestedContext = CompatibilityContext.CreateNoCollect(context.MetadataCatalogs, nestedCells, errors: context.Errors);

            GenericArgumentSchema.CheckCompatibility(nestedContext);
        }
    }
}
