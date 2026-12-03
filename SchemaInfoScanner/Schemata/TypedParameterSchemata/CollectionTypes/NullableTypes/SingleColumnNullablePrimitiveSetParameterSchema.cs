using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Schemata.AttributeCheckers;
using Sdp.Attributes;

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

        if (TryGetAttributeValue<CountRangeAttribute, int>(out var minCount) &&
            TryGetAttributeValue<CountRangeAttribute, int>(out var maxCount, 1))
        {
            if (parts.Length < minCount || parts.Length > maxCount)
            {
                throw CellValueErrors.CountOutOfRange(cell, ColumnNameOf(cell), parts.Length, minCount, maxCount);
            }
        }

        var nestedCells = parts
            .Select(x => new CellData(cell.Address, x.Trim(), cell.Header))
            .ToArray();

        var nestedContext = CompatibilityContext.CreateCollectKey(context.MetadataCatalogs, nestedCells);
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
