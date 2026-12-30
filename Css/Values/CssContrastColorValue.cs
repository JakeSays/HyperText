using System.Text;
using HyperText.Css.Colors;

namespace HyperText.Css.Values;

// Black or white, depending on which one is easier to read on another color.
internal sealed class CssContrastColorValue : CssValue
{
    public CssValue Color { get; }

    public CssContrastColorValue(CssValue color)
    {
        Color = color;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return CssColorComputer.Compute(this, context);
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("contrast-color(");
        Color.AppendTo(output);
        output.Append(')');
    }
}
