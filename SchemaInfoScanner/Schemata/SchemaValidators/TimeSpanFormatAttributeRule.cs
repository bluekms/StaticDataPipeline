using System.Globalization;
using FluentValidation;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes;
using SchemaInfoScanner.Schemata.TypedParameterSchemata.PrimitiveTypes.NullableTypes;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.SchemaValidators;

internal partial class SchemaRuleValidator
{
    private void RegisterTimeSpanFormatAttributeRule()
    {
        When(x => x.HasAttribute<TimeSpanFormatAttribute>(), () =>
        {
            RuleFor(x => x)
                .Must(x =>
                    IsTimeSpanCollection(x) ||
                    x is TimeSpanParameterSchema or NullableTimeSpanParameterSchema)
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.TimeSpanFormatAttributeNotApplicable,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });

        When(x => IsTimeSpanFormatRequired(x), () =>
        {
            RuleFor(x => x)
                .Must(x => x.HasAttribute<TimeSpanFormatAttribute>())
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.TimeSpanFormatAttributeRequired,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });
    }

    private static bool IsTimeSpanFormatRequired(ParameterSchemaBase parameter)
    {
        if (parameter is TimeSpanParameterSchema or NullableTimeSpanParameterSchema)
        {
            return true;
        }

        return IsPrimitiveTimeSpanCollection(parameter);
    }

    private static bool IsTimeSpanCollection(ParameterSchemaBase parameter)
    {
        if (MapTypeChecker.HasTimeSpanProperty(parameter.NamedTypeSymbol))
        {
            return true;
        }

        return IsPrimitiveTimeSpanCollection(parameter);
    }

    private static bool IsPrimitiveTimeSpanCollection(ParameterSchemaBase parameter)
    {
        if (!CollectionTypeChecker.IsPrimitiveCollection(parameter.NamedTypeSymbol))
        {
            return false;
        }

        var typeArgument = parameter.NamedTypeSymbol.TypeArguments.Single();

        return PrimitiveTypeChecker.IsTimeSpanType(typeArgument);
    }
}
