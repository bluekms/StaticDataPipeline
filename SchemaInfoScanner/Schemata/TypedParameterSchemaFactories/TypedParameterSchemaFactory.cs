using System.Globalization;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.CollectionTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.RecordTypes;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemaFactories;

public static class TypedParameterSchemaFactory
{
    public static ParameterSchemaBase Create(
        ParameterName parameterName,
        INamedTypeSymbol parameterSymbol,
        IReadOnlyList<AttributeInfo> attributeList,
        INamedTypeSymbol parentRecordSymbol,
        SchemaFactoryContext context)
    {
        MapTypeChecker.CheckNonNullableKeyAndValue(parameterName, parameterSymbol);

        var recordSymbol = RecordTypeChecker.UnwrapNullable(parameterSymbol);
        var isNullableValueType = !SymbolEqualityComparer.Default.Equals(recordSymbol, parameterSymbol);
        var allowsNull = parameterName.IsNullableTypeSyntax || isNullableValueType;

        if (PrimitiveTypeChecker.IsSupportedPrimitiveType(parameterSymbol))
        {
            return PrimitiveParameterSchemaFactory.Create(parameterName, parameterSymbol, attributeList);
        }
        else if (ArrayTypeChecker.IsPrimitiveArrayType(parameterSymbol))
        {
            var isSingleColumnCollection = AttributeAccessors.HasAttribute<SingleColumnCollectionAttribute>(attributeList);

            return isSingleColumnCollection
                ? PrimitiveArrayParameterSchemaFactory.CreateForSingleColumn(parameterName, parameterSymbol, attributeList)
                : PrimitiveArrayParameterSchemaFactory.Create(parameterName, parameterSymbol, attributeList);
        }
        else if (SetTypeChecker.IsPrimitiveSetType(parameterSymbol))
        {
            var isSingleColumnCollection = AttributeAccessors.HasAttribute<SingleColumnCollectionAttribute>(attributeList);

            return isSingleColumnCollection
                ? PrimitiveSetParameterSchemaFactory.CreateForSingleColumn(parameterName, parameterSymbol, attributeList)
                : PrimitiveSetParameterSchemaFactory.Create(parameterName, parameterSymbol, attributeList);
        }
        else if (RecordTypeChecker.IsSupportedRecordType(recordSymbol))
        {
            return RecordParameterSchemaFactory.Create(
                parameterName,
                recordSymbol,
                attributeList,
                parentRecordSymbol,
                context,
                allowsNull);
        }
        else if (RecordTypeChecker.TryFindNestedRecordTypeSymbol(parentRecordSymbol, recordSymbol, out var nestedRecordSymbol))
        {
            return RecordParameterSchemaFactory.Create(
                parameterName,
                nestedRecordSymbol,
                attributeList,
                parentRecordSymbol,
                context,
                allowsNull);
        }
        else if (ArrayTypeChecker.IsSupportedArrayType(parameterSymbol))
        {
            return RecordArrayParameterSchemaFactory.Create(
                parameterName,
                parameterSymbol,
                attributeList,
                parentRecordSymbol,
                context);
        }
        else if (SetTypeChecker.IsSupportedSetType(parameterSymbol))
        {
            return RecordSetParameterSchemaFactory.Create(
                parameterName,
                parameterSymbol,
                attributeList,
                parentRecordSymbol,
                context);
        }
        else if (MapTypeChecker.IsPrimitiveKeyRecordValueMapType(parameterSymbol))
        {
            return PrimitiveKeyRecordValueMapParameterSchemaFactory.Create(
                parameterName,
                parameterSymbol,
                attributeList,
                parentRecordSymbol,
                context);
        }
        else if (MapTypeChecker.IsRecordKeyAndValueMapType(parameterSymbol))
        {
            return RecordKeyAndValueMapParameterSchemaFactory.Create(
                parameterName,
                parameterSymbol,
                attributeList,
                parentRecordSymbol,
                context);
        }

        if (IsDeclaredOutsideRecordSources(parameterSymbol))
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.TypeNotDeclaredInRecordSources,
                parameterName.Name,
                parameterSymbol.ToDisplayString(),
                parameterName.RecordName.FullName));
        }

        throw new NotSupportedException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.NotSupportedParameterType,
            parameterName.Name,
            parameterSymbol.DisplayName(),
            parameterName.RecordName.FullName));
    }

    internal static bool IsDeclaredOutsideRecordSources(INamedTypeSymbol symbol)
    {
        var underlyingType = symbol.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T
            ? symbol.TypeArguments[0]
            : symbol;

        return underlyingType.TypeKind is TypeKind.Error;
    }
}
