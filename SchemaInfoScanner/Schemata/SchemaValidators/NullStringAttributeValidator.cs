using System.Globalization;
using FluentValidation;
using Microsoft.CodeAnalysis;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.SchemaValidators;

internal partial class SchemaRuleValidator
{
    private void RegisterNullStringAttributeRule()
    {
        When(x => x.HasAttribute<NullStringAttribute>(), () =>
        {
            RuleFor(x => x)
                .Must(x => x.TryGetAttributeValue<NullStringAttribute, string>(out _))
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.AttributeArgumentMustNotBeNull,
                        "NullString",
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });

        // nullable 타입이면 반드시 있어야 한다.
        When(x => x.IsNullable(), () =>
        {
            RuleFor(x => x)
                .Must(x => x.HasAttribute<NullStringAttribute>())
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.NullStringAttributeRequiredForNullable,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });

        // nullable 타입이 사용된 배열이면 반드시 있어야 한다.
        When(IsNullablePrimitiveArray, () =>
        {
            RuleFor(x => x)
                .Must(x => x.HasAttribute<NullStringAttribute>())
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.NullStringAttributeRequiredForNullableArray,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });

        // nullable 타입이 사용된 Set 이라면 반드시 있어야 한다.
        When(IsNullablePrimitiveSet, () =>
        {
            RuleFor(x => x)
                .Must(x => x.HasAttribute<NullStringAttribute>())
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.NullStringAttributeRequiredForNullableSet,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });

        // nullable 타입이 사용된 Dictionary 라면 반드시 있어야 한다.
        When(IsNullablePrimitiveMapValue, () =>
        {
            RuleFor(x => x)
                .Must(x => x.HasAttribute<NullStringAttribute>())
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.NullStringAttributeRequiredForNullableMap,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });

        When(IsDisallowType, () =>
        {
            RuleFor(x => x)
                .Must(x => !x.HasAttribute<NullStringAttribute>())
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.NullStringAttributeNotAllowed,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });
    }

    private static bool IsNullablePrimitiveArray(ParameterSchemaBase parameter)
    {
        if (!ArrayTypeChecker.IsPrimitiveArrayType(parameter.NamedTypeSymbol))
        {
            return false;
        }

        var typeArgument = parameter.NamedTypeSymbol.TypeArguments.Single();

        return typeArgument.NullableAnnotation is NullableAnnotation.Annotated;
    }

    private static bool IsNullablePrimitiveSet(ParameterSchemaBase parameter)
    {
        if (!SetTypeChecker.IsPrimitiveSetType(parameter.NamedTypeSymbol))
        {
            return false;
        }

        var typeArgument = parameter.NamedTypeSymbol.TypeArguments.Single();

        return typeArgument.NullableAnnotation is NullableAnnotation.Annotated;
    }

    private static bool IsNullablePrimitiveMapValue(ParameterSchemaBase parameter)
    {
        if (!MapTypeChecker.IsSupportedMapType(parameter.NamedTypeSymbol))
        {
            return false;
        }

        var valueSymbol = (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments[1];

        return valueSymbol.NullableAnnotation is NullableAnnotation.Annotated;
    }

    private static bool IsDisallowType(ParameterSchemaBase parameter)
    {
        if (!CollectionTypeChecker.IsSupportedCollectionType(parameter.NamedTypeSymbol))
        {
            return !parameter.IsNullable();
        }

        if (MapTypeChecker.IsSupportedMapType(parameter.NamedTypeSymbol))
        {
            var valueSymbol = (INamedTypeSymbol)parameter.NamedTypeSymbol.TypeArguments[1];

            return valueSymbol.NullableAnnotation is not NullableAnnotation.Annotated;
        }

        var typeArgument = parameter.NamedTypeSymbol.TypeArguments.Single();

        return typeArgument.NullableAnnotation is not NullableAnnotation.Annotated;
    }
}
