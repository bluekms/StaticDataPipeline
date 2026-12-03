using System.Globalization;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.NameObjects;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes.NullableTypes;
using SchemaInfoScanner.TypeCheckers;

namespace SchemaInfoScanner.Schemata.TypedParameterSchemaFactories.PrimitiveTypes;

public static class PrimitiveParameterSchemaFactory
{
    public static ParameterSchemaBase Create(
        ParameterName parameterName,
        INamedTypeSymbol parameterSymbol,
        IReadOnlyList<AttributeInfo> attributeList)
    {
        if (!PrimitiveTypeChecker.IsSupportedPrimitiveType(parameterSymbol))
        {
            throw new NotSupportedException(string.Format(
                CultureInfo.CurrentCulture,
                Messages.Composite.FactoryNotSupportedPrimitiveType,
                parameterName.Name,
                parameterSymbol.DisplayName(),
                parameterName.RecordName.FullName));
        }

        var isNullable = PrimitiveTypeChecker.IsNullablePrimitiveType(parameterSymbol);
        var underlyingType = parameterSymbol.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T
            ? parameterSymbol.TypeArguments[0]
            : parameterSymbol;

        if (underlyingType.TypeKind is TypeKind.Enum)
        {
            return isNullable
                ? new NullableEnumParameterSchema(parameterName, parameterSymbol, attributeList)
                : new EnumParameterSchema(parameterName, parameterSymbol, attributeList);
        }

        if (PrimitiveTypeChecker.IsDateTimeType(underlyingType))
        {
            return isNullable
                ? new NullableDateTimeParameterSchema(parameterName, parameterSymbol, attributeList)
                : new DateTimeParameterSchema(parameterName, parameterSymbol, attributeList);
        }

        if (PrimitiveTypeChecker.IsDateTimeOffsetType(underlyingType))
        {
            return isNullable
                ? new NullableDateTimeOffsetParameterSchema(parameterName, parameterSymbol, attributeList)
                : new DateTimeOffsetParameterSchema(parameterName, parameterSymbol, attributeList);
        }

        if (PrimitiveTypeChecker.IsDateOnlyType(underlyingType))
        {
            return isNullable
                ? new NullableDateOnlyParameterSchema(parameterName, parameterSymbol, attributeList)
                : new DateOnlyParameterSchema(parameterName, parameterSymbol, attributeList);
        }

        if (PrimitiveTypeChecker.IsTimeOnlyType(underlyingType))
        {
            return isNullable
                ? new NullableTimeOnlyParameterSchema(parameterName, parameterSymbol, attributeList)
                : new TimeOnlyParameterSchema(parameterName, parameterSymbol, attributeList);
        }

        if (PrimitiveTypeChecker.IsGuidType(underlyingType))
        {
            return isNullable
                ? new NullableGuidParameterSchema(parameterName, parameterSymbol, attributeList)
                : new GuidParameterSchema(parameterName, parameterSymbol, attributeList);
        }

        if (PrimitiveTypeChecker.IsTimeSpanType(underlyingType))
        {
            return isNullable
                ? new NullableTimeSpanParameterSchema(parameterName, parameterSymbol, attributeList)
                : new TimeSpanParameterSchema(parameterName, parameterSymbol, attributeList);
        }

        if (PrimitiveTypeChecker.IsClrPrimitiveType(underlyingType))
        {
            var clrName = PrimitiveTypeChecker.GetLastName(underlyingType);
            if (isNullable)
            {
                return clrName switch
                {
                    "Boolean" => new NullableBooleanParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Char" => new NullableCharParameterSchema(parameterName, parameterSymbol, attributeList),
                    "SByte" => new NullableSByteParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Byte" => new NullableByteParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Int16" => new NullableInt16ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "UInt16" => new NullableUInt16ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Int32" => new NullableInt32ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "UInt32" => new NullableUInt32ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Int64" => new NullableInt64ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "UInt64" => new NullableUInt64ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Single" => new NullableFloatParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Double" => new NullableDoubleParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Decimal" => new NullableDecimalParameterSchema(parameterName, parameterSymbol, attributeList),
                    "String" => new NullableStringParameterSchema(parameterName, parameterSymbol, attributeList),
                    _ => throw new NotSupportedException(
                        string.Format(
                            CultureInfo.CurrentCulture,
                            Messages.Composite.FactoryNotSupportedPrimitiveType,
                            parameterName.Name,
                            parameterSymbol.DisplayName(),
                            parameterName.RecordName.FullName))
                };
            }
            else
            {
                return clrName switch
                {
                    "Boolean" => new BooleanParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Char" => new CharParameterSchema(parameterName, parameterSymbol, attributeList),
                    "SByte" => new SByteParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Byte" => new ByteParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Int16" => new Int16ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "UInt16" => new UInt16ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Int32" => new Int32ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "UInt32" => new UInt32ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Int64" => new Int64ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "UInt64" => new UInt64ParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Single" => new FloatParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Double" => new DoubleParameterSchema(parameterName, parameterSymbol, attributeList),
                    "Decimal" => new DecimalParameterSchema(parameterName, parameterSymbol, attributeList),
                    "String" => new StringParameterSchema(parameterName, parameterSymbol, attributeList),
                    _ => throw new NotSupportedException(
                        string.Format(
                            CultureInfo.CurrentCulture,
                            Messages.Composite.FactoryNotSupportedPrimitiveType,
                            parameterName.Name,
                            parameterSymbol.DisplayName(),
                            parameterName.RecordName.FullName))
                };
            }
        }

        if (isNullable)
        {
            return underlyingType.SpecialType switch
            {
                SpecialType.System_Boolean => new NullableBooleanParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Char => new NullableCharParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_SByte => new NullableSByteParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Byte => new NullableByteParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Int16 => new NullableInt16ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_UInt16 => new NullableUInt16ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Int32 => new NullableInt32ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_UInt32 => new NullableUInt32ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Int64 => new NullableInt64ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_UInt64 => new NullableUInt64ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Single => new NullableFloatParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Double => new NullableDoubleParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Decimal => new NullableDecimalParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_String => new NullableStringParameterSchema(parameterName, parameterSymbol, attributeList),
                _ => throw new NotSupportedException(
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.FactoryNotSupportedPrimitiveType,
                        parameterName.Name,
                        parameterSymbol.DisplayName(),
                        parameterName.RecordName.FullName))
            };
        }
        else
        {
            return underlyingType.SpecialType switch
            {
                SpecialType.System_Boolean => new BooleanParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Char => new CharParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_SByte => new SByteParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Byte => new ByteParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Int16 => new Int16ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_UInt16 => new UInt16ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Int32 => new Int32ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_UInt32 => new UInt32ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Int64 => new Int64ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_UInt64 => new UInt64ParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Single => new FloatParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Double => new DoubleParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_Decimal => new DecimalParameterSchema(parameterName, parameterSymbol, attributeList),
                SpecialType.System_String => new StringParameterSchema(parameterName, parameterSymbol, attributeList),
                _ => throw new NotSupportedException(
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.FactoryNotSupportedPrimitiveType,
                        parameterName.Name,
                        parameterSymbol.DisplayName(),
                        parameterName.RecordName.FullName))
            };
        }
    }
}
