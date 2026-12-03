using System.Globalization;
using FluentValidation;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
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

    private static bool IsRangeApplicable(ParameterSchemaBase parameter)
    {
        return parameter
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
