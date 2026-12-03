using System.Globalization;
using FluentValidation;
using SchemaInfoScanner.Extensions;
using SchemaInfoScanner.Resources;
using Sdp.Attributes;

namespace SchemaInfoScanner.Schemata.SchemaValidators;

internal partial class SchemaRuleValidator
{
    private void RegisterCountRangeAttributeRule()
    {
        When(x => x.HasAttribute<CountRangeAttribute>(), () =>
        {
            RuleFor(x => x)
                .Must(x => x.HasAttribute<SingleColumnCollectionAttribute>())
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.CountRangeAttributeOnlyForSingleColumnCollection,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));

            RuleFor(x => x)
                .Must(x => !x.HasAttribute<LengthAttribute>())
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.CountRangeAndLengthMutuallyExclusive,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));

            RuleFor(x => x)
                .Must(HasNonNegativeMinCount)
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.CountRangeMinMustBeNonNegative,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));

            RuleFor(x => x)
                .Must(HasOrderedBounds)
                .WithMessage(x =>
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Messages.Composite.CountRangeMinMustNotExceedMax,
                        x.ParameterName.Name,
                        x.ParameterName.RecordName.FullName));
        });
    }

    private static bool HasOrderedBounds(ParameterSchemaBase parameter)
    {
        var minCount = parameter.GetAttributeValue<CountRangeAttribute, int>(0);
        var maxCount = parameter.GetAttributeValue<CountRangeAttribute, int>(1);

        return minCount <= maxCount;
    }

    private static bool HasNonNegativeMinCount(ParameterSchemaBase parameter)
    {
        var minCount = parameter.GetAttributeValue<CountRangeAttribute, int>(0);

        return minCount >= 0;
    }
}
