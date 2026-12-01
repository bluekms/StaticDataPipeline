using SchemaInfoScanner.NameObjects;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

public sealed record RecordTypeGenericArgumentSchema(
    RecordTypeGenericArgumentSchema.CollectionKind ContainingType,
    ParameterSchemaBase NestedSchema)
{
    public enum CollectionKind
    {
        Array,
        HashSet,
        DictionaryKey,
        DictionaryValue,
    }

    public ParameterName ParameterName { get; } = NestedSchema.ParameterName;
    public string Name { get; } = $"{NestedSchema.ParameterName.Name}'s <{NestedSchema.GetType().Name}>";
    public string FullName { get; } = $"{NestedSchema.ParameterName.FullName}'s <{NestedSchema.GetType().Name}>";

    public void CheckCompatibility(CompatibilityContext context)
    {
        if (NestedSchema is RecordParameterSchema recordSchema)
        {
            recordSchema.CheckParameters(context);

            return;
        }

        NestedSchema.CheckCompatibility(context);
    }
}
