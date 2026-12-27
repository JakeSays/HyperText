using System.Text;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;

namespace Std.Html.Css.Conditions;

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
