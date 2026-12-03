using System.Globalization;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.RecordTypes;
using SchemaInfoScanner.TypeCheckers;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.RecordTypes;

public class RecordSetParameterSchemaFactory
{
    public static ParameterSchemaBase Create(
        ParameterName parameterName,
        INamedTypeSymbol parameterSymbol,
        IReadOnlyList<AttributeInfo> attributeList,
        INamedTypeSymbol parentRecordSymbol,
        SchemaFactoryContext context)
    {
        if (!SetTypeChecker.IsSupportedSetType(parameterSymbol))
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NotSupportedHashSetType,
                parameterName.Name,
                parameterSymbol.DisplayName(),
                parameterName.RecordName.FullName));
        }

        if (SetTypeChecker.IsPrimitiveSetType(parameterSymbol))
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NotRecordHashSetType,
                parameterName.Name,
                parameterSymbol.DisplayName(),
                parameterName.RecordName.FullName));
        }

        var typeArgumentSymbol = (INamedTypeSymbol)parameterSymbol.TypeArguments.Single();
        if (CollectionTypeChecker.IsSupportedCollectionType(typeArgumentSymbol))
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.NotSupportedNestedCollectionType,
                parameterName.Name,
                typeArgumentSymbol.DisplayName(),
                parameterName.RecordName.FullName));
        }

        var allowsNull = typeArgumentSymbol.NullableAnnotation is NullableAnnotation.Annotated;
        var nestedSchema = RecordParameterSchemaFactory.Create(
            parameterName,
            RecordTypeChecker.UnwrapNullable(typeArgumentSymbol),
            attributeList,
            parentRecordSymbol,
            context,
            allowsNull);

        var genericArgumentSchema = new RecordTypeGenericArgumentSchema(
            RecordTypeGenericArgumentSchema.CollectionKind.HashSet,
            nestedSchema);

        return new RecordSetParameterSchema(
            genericArgumentSchema,
            parameterSymbol,
            attributeList);
    }
}
