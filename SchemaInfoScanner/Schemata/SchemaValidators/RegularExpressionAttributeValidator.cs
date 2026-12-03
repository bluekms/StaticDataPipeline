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
    private void RegisterRegularExpressionAttributeRule()
    {
        When(x => x.HasAttribute<RegularExpressionAttribute>(), () =>
        {
            RuleFor(x => x)
                .Must(x =>
                    IsStringCollection(x) ||
                    x is StringParameterSchema or NullableStringParameterSchema)
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.RegularExpressionAttributeOnlyForString,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });
    }

    private static bool IsStringCollection(ParameterSchemaBase parameter)
    {
        if (!CollectionTypeChecker.IsPrimitiveCollection(parameter.NamedTypeSymbol))
        {
            return false;
        }

        var typeArgument = parameter.NamedTypeSymbol.TypeArguments.Single();

        return typeArgument.SpecialType == SpecialType.System_String;
    }
}
