using System.Globalization;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes.NullableTypes;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.CollectionTypes;

public static class PrimitiveSetParameterSchemaFactory
{
    public static ParameterSchemaBase Create(
        ParameterName parameterName,
        INamedTypeSymbol parameterSymbol,
        IReadOnlyList<AttributeInfo> attributeList)
    {
        if (!SetTypeChecker.IsPrimitiveSetType(parameterSymbol))
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NotSupportedHashSetType,
                parameterName.Name,
                parameterSymbol.DisplayName(),
                parameterName.RecordName.FullName));
        }

        var typeArgumentSymbol = (INamedTypeSymbol)parameterSymbol.TypeArguments.Single();
        var isNullable = PrimitiveTypeChecker.IsNullablePrimitiveType(typeArgumentSymbol);

        var nestedSchema = PrimitiveParameterSchemaFactory.Create(
            parameterName,
            typeArgumentSymbol,
            attributeList);

        PrimitiveTypeChecker.Check(nestedSchema);

        var genericArgumentSchema = new PrimitiveTypeGenericArgumentSchema(
            PrimitiveTypeGenericArgumentSchema.CollectionKind.HashSet,
            nestedSchema);

        return isNullable
            ? new NullablePrimitiveSetParameterSchema(
                genericArgumentSchema,
                parameterSymbol,
                attributeList)
            : new PrimitiveSetParameterSchema(
                genericArgumentSchema,
                parameterSymbol,
                attributeList);
    }

    public static ParameterSchemaBase CreateForSingleColumn(
        ParameterName parameterName,
        INamedTypeSymbol parameterSymbol,
        IReadOnlyList<AttributeInfo> attributeList)
    {
        if (!SetTypeChecker.IsPrimitiveSetType(parameterSymbol))
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NotSupportedHashSetType,
                parameterName.Name,
                parameterSymbol.DisplayName(),
                parameterName.RecordName.FullName));
        }

        var hasSeparator = AttributeAccessors.TryGetAttributeValue<SingleColumnCollectionAttribute, string>(attributeList, out var separator);
        if (!hasSeparator)
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.AttributeArgumentMustNotBeNull,
                "SingleColumnCollection",
                parameterName.Name,
                parameterName.RecordName.FullName));
        }

        var typeArgumentSymbol = (INamedTypeSymbol)parameterSymbol.TypeArguments.Single();
        var isNullable = PrimitiveTypeChecker.IsNullablePrimitiveType(typeArgumentSymbol);

        var nestedSchema = PrimitiveParameterSchemaFactory.Create(
            parameterName,
            typeArgumentSymbol,
            attributeList);

        PrimitiveTypeChecker.Check(nestedSchema);

        var genericArgumentSchema = new PrimitiveTypeGenericArgumentSchema(
            PrimitiveTypeGenericArgumentSchema.CollectionKind.HashSet,
            nestedSchema);

        return isNullable
            ? new SingleColumnNullablePrimitiveSetParameterSchema(
                genericArgumentSchema,
                parameterSymbol,
                attributeList,
                separator)
            : new SingleColumnPrimitiveSetParameterSchema(
                genericArgumentSchema,
                parameterSymbol,
                attributeList,
                separator);
    }
}
