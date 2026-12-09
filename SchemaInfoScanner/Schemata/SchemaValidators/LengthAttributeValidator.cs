using System.Globalization;
using FluentValidation;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
using SchemaInfoScanner.TypeCheckers;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.SchemaValidators;

internal partial class SchemaRuleValidator
{
    private void RegisterLengthAttributeRule()
    {
        When(x => x.HasAttribute<LengthAttribute>(), () =>
        {
            RuleFor(x => x)
                .Must(x => CollectionTypeChecker.IsSupportedCollectionType(x.NamedTypeSymbol))
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.LengthAttributeNotApplicable,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));

            RuleFor(x => x)
                .Must(x => LengthBounds.Find(x.AttributeList)!.Maximum >= 1)
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.LengthMustBePositive,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));

            RuleFor(x => x)
                .Must(x => LengthBounds.Find(x.AttributeList)!.Minimum >= 0)
                .When(x => LengthBounds.Find(x.AttributeList)!.Maximum >= 1)
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.LengthMinimumMustBeNonNegative,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));

            RuleFor(x => x)
                .Must(HasOrderedLengthBounds)
                .When(HasNonNegativeLengthBounds)
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.LengthMinimumMustNotExceedMaximum,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));

            RuleFor(x => x)
                .Must(HasDifferentRangeBounds)
                .When(HasNonNegativeLengthBounds)
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.LengthRangeBoundsMustDiffer,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName,
                        LengthBounds.Find(x.AttributeList)!.Maximum));
        });
    }

    private static bool HasDifferentRangeBounds(ParameterSchemaBase parameter)
    {
        var bounds = LengthBounds.Find(parameter.AttributeList)!;

        return !bounds.IsRangeForm || bounds.Minimum != bounds.Maximum;
    }

    private static bool HasNonNegativeLengthBounds(ParameterSchemaBase parameter)
    {
        var bounds = LengthBounds.Find(parameter.AttributeList)!;

        return bounds.Minimum >= 0 && bounds.Maximum >= 1;
    }

    private static bool HasOrderedLengthBounds(ParameterSchemaBase parameter)
    {
        var bounds = LengthBounds.Find(parameter.AttributeList)!;

        return bounds.Minimum <= bounds.Maximum;
    }
}
