using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A change of a counter, such as "chapter 1".
internal sealed class CssCounterValue : CssValue
{
    public string Name { get; }

    // The new value, or the difference from the old one.
    public CssValue Number { get; }

    public CssCounterValue(string name, CssValue number)
    {
        Name = name;
        Number = number;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssCounterValue(Name, Number.Compute(context));
    }

    public override void AppendTo(StringBuilder output)
    {
        CssTextFormat.AppendIdentifier(output, Name);
        output.Append(' ');
        Number.AppendTo(output);
    }
}
