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

public static class SetTypeChecker
{
    public static void Check(
        ParameterSchemaBase parameter,
        RecordSchemaCatalog recordSchemaCatalog,
        HashSet<RecordName> visited,
        ILogger logger)
    {
        if (!IsSupportedSetType(parameter.NamedTypeSymbol))
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ExpectedHashSetType,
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
            NullableSingleValueRecordChecker.CheckElement(parameter, Messages.Composite.NullableRecordHashSetNotSupported);
        }

        if (parameter.HasAttribute<SingleColumnCollectionAttribute>())
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.SingleColumnHashSetOnlyPrimitive,
                parameter.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName));
        }

        var innerRecordSchema = parameter.FindInnerRecordSchema(recordSchemaCatalog);
        RecordTypeChecker.CheckHasParameters(parameter, innerRecordSchema);
        SingleValueRecordChecker.CheckElement(parameter);
        RecordTypeChecker.Check(innerRecordSchema, recordSchemaCatalog, visited, logger);
    }

    public static bool IsSupportedSetType(INamedTypeSymbol symbol)
    {
        if (symbol.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T ||
            symbol.TypeArguments is not [INamedTypeSymbol])
        {
            return false;
        }

        return symbol.Name == "FrozenSet" && symbol.Arity == 1;
    }

    public static bool IsPrimitiveSetType(INamedTypeSymbol symbol)
    {
        if (!IsSupportedSetType(symbol))
        {
            return false;
        }

        var typeArgument = (INamedTypeSymbol)symbol.TypeArguments.Single();

        return PrimitiveTypeChecker.IsSupportedPrimitiveType(typeArgument);
    }
}
