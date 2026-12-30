using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Conditions;

// Compares two or three values in the style of a container, such as "10px < --size < 20px".
internal sealed class CssStyleRangeTest : CssCondition
{
    public CssUnparsedValue First { get; }

    public CssFeatureOperator FirstOperator { get; }

    public CssUnparsedValue Second { get; }

    public CssFeatureOperator SecondOperator { get; }

    public CssUnparsedValue? Third { get; }

    public CssStyleRangeTest(
        CssUnparsedValue first,
        CssFeatureOperator firstOperator,
        CssUnparsedValue second,
        CssFeatureOperator secondOperator = CssFeatureOperator.None,
        CssUnparsedValue? third = null)
    {
        First = first;
        FirstOperator = firstOperator;
        Second = second;
        SecondOperator = secondOperator;
        Third = third;
    }

    public override void AppendTo(StringBuilder output)
    {
        First.AppendTo(output);
        output.Append(CssFeatureTest.GetText(FirstOperator));
        Second.AppendTo(output);
        if (Third is not null)
        {
            output.Append(CssFeatureTest.GetText(SecondOperator));
            Third.AppendTo(output);
        }
    }
}
