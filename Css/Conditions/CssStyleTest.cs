using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Conditions;

// Tests a custom property of a container: "--theme" or "--theme: dark".
internal sealed class CssStyleTest : CssCondition
{
    // The name with "--".
    public string Name { get; }

    // If the value is missing, the property only has to be different from its initial value.
    public CssValue? Value { get; }

    public CssStyleTest(string name, CssValue? value)
    {
        Name = name;
        Value = value;
    }

    public override void AppendTo(StringBuilder output)
    {
        CssTextFormat.AppendIdentifier(output, Name);
        if (Value is not null)
        {
            output.Append(": ");
            Value.AppendTo(output);
        }
    }
}
