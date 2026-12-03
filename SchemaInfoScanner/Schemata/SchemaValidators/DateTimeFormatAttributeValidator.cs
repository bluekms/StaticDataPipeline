using System.Globalization;
using FluentValidation;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes.NullableTypes;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.SchemaValidators;

internal partial class SchemaRuleValidator
{
    private void RegisterDateTimeFormatAttributeRule()
    {
        When(x => x.HasAttribute<DateTimeFormatAttribute>(), () =>
        {
            RuleFor(x => x)
                .Must(x =>
                    IsDateTimeFormatCollection(x) ||
                    IsDateTimeFormatParameterSchema(x))
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.DateTimeFormatAttributeNotApplicable,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });

        When(x => IsDateTimeFormatRequired(x), () =>
        {
            RuleFor(x => x)
                .Must(x => x.HasAttribute<DateTimeFormatAttribute>())
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.DateTimeFormatAttributeRequired,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });
    }

    private static bool IsDateTimeFormatRequired(ParameterSchemaBase parameter)
    {
        if (IsDateTimeFormatParameterSchema(parameter))
        {
            return true;
        }

        return IsPrimitiveDateTimeFormatCollection(parameter);
    }

    private static bool IsDateTimeFormatParameterSchema(ParameterSchemaBase parameter)
    {
        return parameter
            is DateTimeParameterSchema or NullableDateTimeParameterSchema
            or DateTimeOffsetParameterSchema or NullableDateTimeOffsetParameterSchema
            or DateOnlyParameterSchema or NullableDateOnlyParameterSchema
            or TimeOnlyParameterSchema or NullableTimeOnlyParameterSchema;
    }

    private static bool IsDateTimeFormatCollection(ParameterSchemaBase parameter)
    {
        if (MapTypeChecker.HasDateTimeFormatProperty(parameter.NamedTypeSymbol))
        {
            return true;
        }

        return IsPrimitiveDateTimeFormatCollection(parameter);
    }

    private static bool IsPrimitiveDateTimeFormatCollection(ParameterSchemaBase parameter)
    {
        if (!CollectionTypeChecker.IsPrimitiveCollection(parameter.NamedTypeSymbol))
        {
            return false;
        }

        var typeArgument = parameter.NamedTypeSymbol.TypeArguments.Single();

        return PrimitiveTypeChecker.IsDateTimeFormatType(typeArgument);
    }
}
