using System.Globalization;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;
using SchemaInfoScanner.TypeCheckers;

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
        if (!PrimitiveTypeChecker.IsSupportedPrimitiveType(keySymbol))
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.FactoryDictionaryKeyMustBePrimitiveType,
                parameterName.Name,
                parameterSymbol.DisplayName(),
                parameterName.RecordName.FullName));
        }

        var valueSymbol = (INamedTypeSymbol)parameterSymbol.TypeArguments[1];
        if (!RecordTypeChecker.IsSupportedRecordType(valueSymbol))
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.FactoryDictionaryValueMustBeRecordType,
                parameterName.Name,
                parameterSymbol.DisplayName(),
                parameterName.RecordName.FullName));
        }

        var keySchema = new PrimitiveTypeGenericArgumentSchema(
            PrimitiveTypeGenericArgumentSchema.CollectionKind.DictionaryKey,
            PrimitiveParameterSchemaFactory.Create(parameterName, keySymbol, attributeList));

        var valueSchema = new RecordTypeGenericArgumentSchema(
            RecordTypeGenericArgumentSchema.CollectionKind.DictionaryValue,
            RecordParameterSchemaFactory.Create(parameterName, valueSymbol, attributeList, parentRecordSymbol, context));

        return new PrimitiveKeyRecordValueMapSchema(keySchema, valueSchema, parameterSymbol, attributeList);
    }
}
