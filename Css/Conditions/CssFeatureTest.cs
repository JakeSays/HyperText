using System;
using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Conditions;

// Compares a feature with up to two values: "width", "min-width: 100px" or "100px < width <=
// 500px".
internal sealed class CssFeatureTest : CssCondition
{
    public CssMediaFeatureDefinition Definition { get; }

    public CssFeaturePrefix Prefix { get; }

    // The value in front of the feature.
    public CssValue? LeftValue { get; }

    public CssFeatureOperator LeftOperator { get; }

    // The value after the feature. The operator is missing if there is a colon.
    public CssValue? RightValue { get; }

    public CssFeatureOperator RightOperator { get; }

    public CssFeatureTest(CssMediaFeatureDefinition definition, CssFeaturePrefix prefix, CssValue? value)
    {
        Definition = definition;
        Prefix = prefix;
        RightValue = value;
    }

    public CssFeatureTest(
        CssMediaFeatureDefinition definition,
        CssValue? leftValue,
        CssFeatureOperator leftOperator,
        CssValue? rightValue,
        CssFeatureOperator rightOperator)
    {
        Definition = definition;
        LeftValue = leftValue;
        LeftOperator = leftOperator;
        RightValue = rightValue;
        RightOperator = rightOperator;
    }

    public override void AppendTo(StringBuilder output)
    {
        if (LeftValue is not null)
        {
            LeftValue.AppendTo(output);
            output.Append(GetText(LeftOperator));
        }

        var name = Prefix switch
        {
            CssFeaturePrefix.None => Definition.Name,
            CssFeaturePrefix.Minimum => Definition.MinimumName,
            CssFeaturePrefix.Maximum => Definition.MaximumName,
            _ => throw new InvalidOperationException("The prefix is not defined."),
        };
        output.Append(name);
        if (RightValue is not null)
        {
            output.Append(GetText(RightOperator));
            RightValue.AppendTo(output);
        }
    }

    // The sign with the spaces around it.
    public static string GetText(CssFeatureOperator featureOperator)
    {
        return featureOperator switch
        {
            CssFeatureOperator.None => ": ",
            CssFeatureOperator.Equal => " = ",
            CssFeatureOperator.Less => " < ",
            CssFeatureOperator.LessOrEqual => " <= ",
            CssFeatureOperator.Greater => " > ",
            CssFeatureOperator.GreaterOrEqual => " >= ",
            _ => throw new ArgumentOutOfRangeException(nameof(featureOperator), featureOperator, "The operator is not defined."),
        };
    }
}
