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
        NestedSchema.CheckCompatibility(context);
    }
}
