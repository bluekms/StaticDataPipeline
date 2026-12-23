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
                        x.ParameterName.RecordName.FullName))
                .DependentRules(() =>
                {
                    RuleFor(x => x)
                        .Must(HasTwoArguments)
                        .WithMessage(x =>
                            string.Format(
                                CultureInfo.CurrentCulture,
                                Messages.Composite.RangeMustHaveTwoArguments,
                                x.ParameterName.Name,
                                x.ParameterName.RecordName.FullName));

                    RuleFor(x => x)
                        .Must(HasNoNullBound)
                        .WithMessage(x =>
                            string.Format(
                                CultureInfo.CurrentCulture,
                                Messages.Composite.RangeBoundMustNotBeNull,
                                x.ParameterName.Name,
                                x.ParameterName.RecordName.FullName));

                    RuleFor(x => x)
                        .Must(IsNumericFormOnNumericType)
                        .WithMessage(x =>
                            string.Format(
                                CultureInfo.CurrentCulture,
                                Messages.Composite.RangeNumericFormOnlyForNumeric,
                                x.ParameterName.Name,
                                x.ParameterName.RecordName.FullName));
                });
        });
    }

    // 컬렉션에 붙인 [Range] 는 원소마다 검사하므로 원소 타입으로 판단한다.
    private static ParameterSchemaBase ElementSchemaOf(ParameterSchemaBase parameter)
    {
        return parameter switch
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
    }

    private static bool HasTwoArguments(ParameterSchemaBase parameter)
    {
        var attributeName = AttributeAccessors.AttributeName<RangeAttribute>();
        var arguments = parameter.AttributeList.Single(x => x.Name == attributeName).Arguments;

        return arguments.Count == 2;
    }

    // [Range] 의 타입을 찾지 못한 채 읽은 default 는 타입을 알 수 없다. 다른 경계가 문자열이면 문자열 형태이므로 null 이다.
    private static bool HasNoNullBound(ParameterSchemaBase parameter)
    {
        var attributeName = AttributeAccessors.AttributeName<RangeAttribute>();
        var arguments = parameter.AttributeList.Single(x => x.Name == attributeName).Arguments;
        if (arguments.Count != 2)
        {
            return true;
        }

        var isStringForm = arguments.Any(x => x.Value is string);

        return !arguments.Any(x => x.Value is null && (x.IsConstant || (isStringForm && x.Text == "default")));
    }

    // 숫자를 적는 [Range(min, max)] 는 숫자형에만 쓴다. 그 밖의 타입은 [Range("min", "max")] 로 적는다.
    private static bool IsNumericFormOnNumericType(ParameterSchemaBase parameter)
    {
        var attributeName = AttributeAccessors.AttributeName<RangeAttribute>();
        var arguments = parameter.AttributeList.Single(x => x.Name == attributeName).Arguments;
        if (arguments.Count != 2)
        {
            return true;
        }

        if (arguments[0].Value is string)
        {
            return true;
        }

        if (!HasNoNullBound(parameter))
        {
            return true;
        }

        return IsNumeric(ElementSchemaOf(parameter));
    }

    private static bool IsRangeApplicable(ParameterSchemaBase parameter)
    {
        var elementSchema = ElementSchemaOf(parameter);
        if (IsNumeric(elementSchema))
        {
            return true;
        }

        return elementSchema
            is CharParameterSchema or NullableCharParameterSchema
            or DateTimeParameterSchema or NullableDateTimeParameterSchema
            or DateTimeOffsetParameterSchema or NullableDateTimeOffsetParameterSchema
            or DateOnlyParameterSchema or NullableDateOnlyParameterSchema
            or TimeOnlyParameterSchema or NullableTimeOnlyParameterSchema
            or TimeSpanParameterSchema or NullableTimeSpanParameterSchema
            or StringParameterSchema or NullableStringParameterSchema
            or EnumParameterSchema or NullableEnumParameterSchema;
    }

    private static bool IsNumeric(ParameterSchemaBase schema)
    {
        return schema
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
            or DecimalParameterSchema or NullableDecimalParameterSchema;
    }
}
