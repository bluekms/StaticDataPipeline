using System.Globalization;
using FluentValidation;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.CollectionTypes.NullableTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes.NullableTypes;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.SchemaValidators;

internal partial class SchemaRuleValidator
{
    private void RegisterRangeAttributeNotApplicableRule()
    {
        When(x => x.HasAttribute<RangeAttribute>(), () =>
        {
            RuleFor(x => x)
                .Must(IsRangeApplicable)
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.RangeAttributeNotApplicable,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });
    }

    // 컬렉션에 붙인 [Range] 는 원소마다 검사하므로 원소 타입으로 판단한다.
    private static bool IsRangeApplicable(ParameterSchemaBase parameter)
    {
        var elementSchema = parameter switch
        {
            PrimitiveArrayParameterSchema array => array.GenericArgumentSchema.NestedSchema,
            PrimitiveSetParameterSchema set => set.GenericArgumentSchema.NestedSchema,
            SingleColumnPrimitiveArrayParameterSchema array => array.GenericArgumentSchema.NestedSchema,
            SingleColumnPrimitiveSetParameterSchema set => set.GenericArgumentSchema.NestedSchema,
            NullablePrimitiveArrayParameterSchema array => array.GenericArgumentSchema.NestedSchema,
            NullablePrimitiveSetParameterSchema set => set.GenericArgumentSchema.NestedSchema,
            SingleColumnNullablePrimitiveArrayParameterSchema array => array.GenericArgumentSchema.NestedSchema,
            SingleColumnNullablePrimitiveSetParameterSchema set => set.GenericArgumentSchema.NestedSchema,
            _ => parameter,
        };

        return elementSchema
            is ByteParameterSchema or NullableByteParameterSchema
            or SByteParameterSchema or NullableSByteParameterSchema
            or Int16ParameterSchema or NullableInt16ParameterSchema
            or UInt16ParameterSchema or NullableUInt16ParameterSchema
            or Int32ParameterSchema or NullableInt32ParameterSchema
            or UInt32ParameterSchema or NullableUInt32ParameterSchema
            or Int64ParameterSchema or NullableInt64ParameterSchema
            or UInt64ParameterSchema or NullableUInt64ParameterSchema
            or FloatParameterSchema or NullableFloatParameterSchema
            or DoubleParameterSchema or NullableDoubleParameterSchema
            or DecimalParameterSchema or NullableDecimalParameterSchema
            or CharParameterSchema or NullableCharParameterSchema
            or DateTimeParameterSchema or NullableDateTimeParameterSchema
            or DateTimeOffsetParameterSchema or NullableDateTimeOffsetParameterSchema
            or DateOnlyParameterSchema or NullableDateOnlyParameterSchema
            or TimeOnlyParameterSchema or NullableTimeOnlyParameterSchema
            or TimeSpanParameterSchema or NullableTimeSpanParameterSchema
            or StringParameterSchema or NullableStringParameterSchema
            or EnumParameterSchema or NullableEnumParameterSchema;
    }
}
