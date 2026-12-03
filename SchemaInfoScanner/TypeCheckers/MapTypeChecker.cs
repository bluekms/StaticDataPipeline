using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using SchemaInfoScanner.Catalogs;
using SchemaInfoScanner.Exceptions;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata;
using Sdp.Attributes;

namespace SchemaInfoScanner.TypeCheckers;

public static class MapTypeChecker
{
    public static void Check(
        ParameterSchemaBase parameter,
        RecordSchemaCatalog recordSchemaCatalog,
        HashSet<RecordName> visited,
        ILogger logger)
    {
        if (!IsSupportedMapType(parameter.NamedTypeSymbol))
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.ExpectedDictionaryType,
                parameter.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName));
        }

        var keySymbol = (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments[0];
        if (keySymbol.NullableAnnotation is NullableAnnotation.Annotated)
        {
            throw NullableKey(parameter.ParameterName);
        }

        var valueSymbol = (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments[1];

        if (PrimitiveTypeChecker.IsSupportedPrimitiveType(valueSymbol))
        {
            return;
        }

        if (valueSymbol.NullableAnnotation is NullableAnnotation.Annotated)
        {
            throw NullableValue(parameter.ParameterName);
        }

        var valueRecordSchema = RecordTypeChecker.CheckAndGetSchema(parameter, valueSymbol, recordSchemaCatalog, visited, logger);

        var valueRecordKeyParameterSchemata = valueRecordSchema.ParameterSchemata
            .Where(x => x.HasAttribute<KeyAttribute>())
            .ToList();

        if (valueRecordKeyParameterSchemata.Count == 0)
        {
            throw new InvalidAttributeUsageException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.KeyAttributeRequiredInDictionaryValue,
                valueRecordSchema.RecordName.FullName,
                parameter.ParameterName.Name,
                parameter.ParameterName.RecordName.FullName));
        }

        if (valueRecordKeyParameterSchemata.Count > 1)
        {
            throw new InvalidAttributeUsageException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.StaticDataRecordMustHaveAtMostOneKey,
                valueRecordSchema.RecordName.FullName));
        }

        var valueRecordKeyParameterSchema = valueRecordKeyParameterSchemata[0];

        if (RecordTypeChecker.IsSupportedRecordType(keySymbol))
        {
            var keyRecordSchema = RecordTypeChecker.CheckAndGetSchema(parameter, keySymbol, recordSchemaCatalog, visited, logger);

            var valueRecordKeyParameterRecordName = new RecordName(valueRecordKeyParameterSchema.NamedTypeSymbol);
            if (!keyRecordSchema.RecordName.Equals(valueRecordKeyParameterRecordName))
            {
                throw KeyTypeMismatch(parameter, keySymbol, valueRecordSchema, valueRecordKeyParameterSchema);
            }

            return;
        }

        var isSameType = IsSamePrimitiveType(keySymbol, valueRecordKeyParameterSchema.NamedTypeSymbol);
        if (!isSameType)
        {
            throw KeyTypeMismatch(parameter, keySymbol, valueRecordSchema, valueRecordKeyParameterSchema);
        }
    }

    private static NotSupportedException KeyTypeMismatch(
        ParameterSchemaBase parameter,
        INamedTypeSymbol keySymbol,
        RecordSchema valueRecordSchema,
        ParameterSchemaBase valueRecordKeyParameterSchema)
    {
        return new NotSupportedException(string.Format(
            CultureInfo.CurrentCulture,
            Messages.Composite.DictionaryKeyValueMustBeSameType,
            parameter.ParameterName.Name,
            keySymbol.DisplayName(),
            valueRecordSchema.RecordName.FullName,
            valueRecordKeyParameterSchema.ParameterName.Name,
            valueRecordKeyParameterSchema.NamedTypeSymbol.DisplayName(),
            parameter.ParameterName.RecordName.FullName));
    }

    public static bool IsSupportedMapType(INamedTypeSymbol symbol)
    {
        if (symbol.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T ||
            symbol.TypeArguments is not [INamedTypeSymbol, INamedTypeSymbol])
        {
            return false;
        }

        return symbol.Name == "FrozenDictionary" && symbol.Arity == 2;
    }

    public static void CheckNonNullableKeyAndValue(ParameterName parameterName, INamedTypeSymbol symbol)
    {
        if (!IsSupportedMapType(symbol))
        {
            return;
        }

        var keySymbol = (INamedTypeSymbol)symbol.TypeArguments[0];
        if (keySymbol.NullableAnnotation is NullableAnnotation.Annotated)
        {
            throw NullableKey(parameterName);
        }

        var valueSymbol = (INamedTypeSymbol)symbol.TypeArguments[1];
        if (valueSymbol.NullableAnnotation is NullableAnnotation.Annotated)
        {
            throw NullableValue(parameterName);
        }
    }

    public static bool IsPrimitiveKeyRecordValueMapType(INamedTypeSymbol symbol)
    {
        if (!IsSupportedMapType(symbol))
        {
            return false;
        }

        var keySymbol = (INamedTypeSymbol)symbol.TypeArguments[0];
        var valueSymbol = (INamedTypeSymbol)symbol.TypeArguments[1];

        return PrimitiveTypeChecker.IsSupportedPrimitiveType(keySymbol) &&
               RecordTypeChecker.IsSupportedRecordType(valueSymbol);
    }

    public static bool IsRecordKeyAndValueMapType(INamedTypeSymbol symbol)
    {
        if (!IsSupportedMapType(symbol))
        {
            return false;
        }

        var keySymbol = (INamedTypeSymbol)symbol.TypeArguments[0];
        var valueSymbol = (INamedTypeSymbol)symbol.TypeArguments[1];

        return RecordTypeChecker.IsSupportedRecordType(keySymbol) &&
               RecordTypeChecker.IsSupportedRecordType(valueSymbol);
    }

    public static bool HasDateTimeFormatProperty(INamedTypeSymbol symbol)
    {
        if (!IsSupportedMapType(symbol))
        {
            return false;
        }

        var keyTypeArgument = symbol.TypeArguments.First();
        if (PrimitiveTypeChecker.IsDateTimeFormatType(keyTypeArgument))
        {
            return true;
        }

        var valueTypeArgument = symbol.TypeArguments.Last();
        if (PrimitiveTypeChecker.IsDateTimeFormatType(valueTypeArgument))
        {
            return true;
        }

        return valueTypeArgument
            .GetMembers()
            .OfType<IPropertySymbol>()
            .Where(x => !x.IsStatic)
            .Where(x => x.DeclaredAccessibility == Accessibility.Public)
            .Select(x => x.Type)
            .Any(PrimitiveTypeChecker.IsDateTimeFormatType);
    }

    public static bool HasTimeSpanProperty(INamedTypeSymbol symbol)
    {
        if (!IsSupportedMapType(symbol))
        {
            return false;
        }

        var keyTypeArgument = symbol.TypeArguments.First();
        if (PrimitiveTypeChecker.IsTimeSpanType(keyTypeArgument))
        {
            return true;
        }

        var valueTypeArgument = symbol.TypeArguments.Last();
        if (PrimitiveTypeChecker.IsTimeSpanType(valueTypeArgument))
        {
            return true;
        }

        return valueTypeArgument
            .GetMembers()
            .OfType<IPropertySymbol>()
            .Where(x => !x.IsStatic)
            .Where(x => x.DeclaredAccessibility == Accessibility.Public)
            .Select(x => x.Type)
            .Any(PrimitiveTypeChecker.IsTimeSpanType);
    }

    private static bool IsSamePrimitiveType(INamedTypeSymbol keySymbol, INamedTypeSymbol valueSymbol)
    {
        if (keySymbol.SpecialType is not SpecialType.None &&
            keySymbol.SpecialType == valueSymbol.SpecialType)
        {
            return true;
        }

        if (SymbolEqualityComparer.Default.Equals(keySymbol, valueSymbol) ||
            PrimitiveTypeChecker.GetLastName(keySymbol) == PrimitiveTypeChecker.GetLastName(valueSymbol))
        {
            return true;
        }

        if (keySymbol.TypeKind is not TypeKind.Enum || valueSymbol.TypeKind is not TypeKind.Enum)
        {
            return false;
        }

        return keySymbol.Name == valueSymbol.Name;
    }

    private static NotSupportedException NullableKey(ParameterName parameterName)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.DictionaryKeyMustBeNonNullable, parameterName.Name, parameterName.RecordName.FullName);

        return new NotSupportedException(message);
    }

    private static NotSupportedException NullableValue(ParameterName parameterName)
    {
        var message = string.Format(CultureInfo.CurrentCulture, Messages.Composite.DictionaryValueMustBeNonNullable, parameterName.Name, parameterName.RecordName.FullName);

        return new NotSupportedException(message);
    }
}
