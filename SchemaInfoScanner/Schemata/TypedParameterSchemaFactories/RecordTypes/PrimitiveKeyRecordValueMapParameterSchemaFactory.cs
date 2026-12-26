using Microsoft.CodeAnalysis;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.RecordTypes;

public static class PrimitiveKeyRecordValueMapParameterSchemaFactory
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
        var keySchema = new PrimitiveTypeGenericArgumentSchema(
            PrimitiveTypeGenericArgumentSchema.CollectionKind.DictionaryKey,
            PrimitiveParameterSchemaFactory.Create(parameterName, keySymbol, attributeList));

        var valueSchema = new RecordTypeGenericArgumentSchema(
            RecordTypeGenericArgumentSchema.CollectionKind.DictionaryValue,
            RecordParameterSchemaFactory.Create(parameterName, valueSymbol, attributeList, parentRecordSymbol, context));

        return new PrimitiveKeyRecordValueMapSchema(keySchema, valueSchema, parameterSymbol, attributeList);
    }
}
