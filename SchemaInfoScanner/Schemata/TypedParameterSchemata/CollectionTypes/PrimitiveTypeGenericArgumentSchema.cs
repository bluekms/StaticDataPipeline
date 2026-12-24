using SchemaInfoScanner.NameObjects;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes;

public sealed record PrimitiveTypeGenericArgumentSchema(
    PrimitiveTypeGenericArgumentSchema.CollectionKind ContainingType,
    ParameterSchemaBase NestedSchema)
{
    public enum CollectionKind
    {
        SingleColumnArray,
        Array,
        SingleColumnHashSet,
        HashSet,
        DictionaryKey,
        DictionaryValue,
    }

    public ParameterName ParameterName { get; } = NestedSchema.ParameterName;
    public string Name { get; } = $"{NestedSchema.ParameterName.Name}'s <{NestedSchema.GetType().Name}>";
    public string FullName { get; } = $"{NestedSchema.ParameterName.FullName}'s <{NestedSchema.GetType().Name}>";

    public void CheckCompatibility(CompatibilityContext context)
    {
        var startPosition = context.Position;
        try
        {
            NestedSchema.CheckCompatibility(context);
        }
        catch (Exception e) when (context.Errors is not null)
        {
            // 원소 하나는 셀 하나다. 다음 원소를 이어서 검사하도록 위치를 이 셀 다음으로 옮긴다.
            context.Errors.Add(e);
            context.Skip(startPosition + 1 - context.Position);
        }
    }
}
