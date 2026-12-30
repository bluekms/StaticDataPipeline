using Microsoft.CodeAnalysis;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

public sealed record RecordSetParameterSchema(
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

        var startPosition = context.Position;
        var keyContext = CompatibilityContext.CreateCollectKey(context.MetadataCatalogs, context.Cells, startPosition, context.PathPrefix, context.Errors);

        for (var i = 0; i < length; i++)
        {
            var previousPath = keyContext.EnterPath(FormattableString.Invariant($"{ColumnName}[{i}]."));
            keyContext.BeginKeyScope();
            GenericArgumentSchema.CheckCompatibility(keyContext);
            keyContext.EndKeyScope();
            keyContext.RestorePath(previousPath);
        }

        keyContext.ValidateNoDuplicates();
        context.Skip(keyContext.Position - startPosition);
    }

    private void CheckSingleColumn(CompatibilityContext context, string separator)
    {
        var nestedCells = ConsumeSingleColumnElements(context, separator);

        var nestedContext = CompatibilityContext.CreateCollectKey(context.MetadataCatalogs, nestedCells, errors: context.Errors);
        for (var i = 0; i < nestedCells.Count; i++)
        {
            nestedContext.BeginKeyScope();
            GenericArgumentSchema.CheckCompatibility(nestedContext);
            nestedContext.EndKeyScope();

            // 조각들은 헤더가 같아서 래퍼 안쪽 값의 오류가 위치를 마지막 조각 뒤로 옮길 수 있다.
            nestedContext.Skip(i + 1 - nestedContext.Position);
        }

        nestedContext.ValidateNoDuplicates();
    }
}
