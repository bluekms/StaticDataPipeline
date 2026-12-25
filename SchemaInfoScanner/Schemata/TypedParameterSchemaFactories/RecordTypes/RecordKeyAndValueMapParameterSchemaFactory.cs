using Microsoft.CodeAnalysis;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.RecordTypes;

public static class RecordKeyAndValueMapParameterSchemaFactory
{
    public static ParameterSchemaBase Create(
        ParameterName parameterName,
        INamedTypeSymbol parameterSymbol,
        IReadOnlyList<AttributeInfo> attributeList,
        INamedTypeSymbol parentRecordSymbol,
        SchemaFactoryContext context)
    {
        var keySymbol = (INamedTypeSymbol)parameterSymbol.TypeArguments[0];
        var valueSymbol = (INamedTypeSymbol)parameterSymbol.TypeArguments[1];
        var keySchema = new RecordTypeGenericArgumentSchema(
            RecordTypeGenericArgumentSchema.CollectionKind.DictionaryKey,
            RecordParameterSchemaFactory.Create(parameterName, keySymbol, attributeList, parentRecordSymbol, context));

        var valueSchema = new RecordTypeGenericArgumentSchema(
            RecordTypeGenericArgumentSchema.CollectionKind.DictionaryValue,
            RecordParameterSchemaFactory.Create(parameterName, valueSymbol, attributeList, parentRecordSymbol, context));

        return new RecordKeyRecordValueMapSchema(keySchema, valueSchema, parameterSymbol, attributeList);
    }
}
