using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

public sealed record PrimitiveKeyRecordValueMapSchema(
    PrimitiveTypeGenericArgumentSchema KeySchema,
    RecordTypeGenericArgumentSchema ValueSchema,
    INamedTypeSymbol NamedTypeSymbol,
    IReadOnlyList<AttributeInfo> AttributeList)
    : ParameterSchemaBase(KeySchema.ParameterName, NamedTypeSymbol, AttributeList)
{
    protected override void OnCheckCompatibility(CompatibilityContext context)
    {
        var length = ResolveLength(context);
        MapCompatibilityChecker.Check(context, ParameterName, ColumnName, length, ValueSchema);
    }
}
