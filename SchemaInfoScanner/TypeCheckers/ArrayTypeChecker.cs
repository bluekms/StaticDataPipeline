using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata;
using Sdp.Attributes;

namespace SchemaInfoScanner.TypeCheckers;

internal static class ArrayTypeChecker
{
    public static void Check(
        ParameterSchemaBase parameter,
        RecordSchemaCatalog recordSchemaCatalog,
        HashSet<RecordName> visited,
        ILogger logger)
    {
        if (!IsSupportedArrayType(parameter.NamedTypeSymbol))
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ExpectedArrayType,
                parameter.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName));
        }

        var typeArgument = (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments.Single();

        if (PrimitiveTypeChecker.IsSupportedPrimitiveType(typeArgument))
        {
            return;
        }

        if (typeArgument.NullableAnnotation is NullableAnnotation.Annotated)
        {
            NullableSingleValueRecordChecker.CheckElement(parameter, Messages.Composite.NullableRecordArrayNotSupported);
        }

        if (parameter.HasAttribute<SingleColumnCollectionAttribute>())
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.SingleColumnArrayOnlyPrimitive,
                parameter.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName));
        }

        var innerRecordSchema = parameter.FindInnerRecordSchema(recordSchemaCatalog);
        RecordTypeChecker.CheckHasParameters(parameter, innerRecordSchema);
        SingleValueRecordChecker.CheckElement(parameter);
        RecordTypeChecker.Check(innerRecordSchema, recordSchemaCatalog, visited, logger);
    }

    public static bool IsSupportedArrayType(INamedTypeSymbol symbol)
    {
        if (symbol.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T ||
            symbol.TypeArguments is not [INamedTypeSymbol])
        {
            return false;
        }

        return symbol.Name == "ImmutableArray" && symbol.Arity == 1;
    }

    public static bool IsPrimitiveArrayType(INamedTypeSymbol symbol)
    {
        if (!IsSupportedArrayType(symbol))
        {
            return false;
        }

        var typeArgument = (INamedTypeSymbol)symbol.TypeArguments.Single();

        return PrimitiveTypeChecker.IsSupportedPrimitiveType(typeArgument);
    }
}
