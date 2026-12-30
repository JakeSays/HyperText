using System.Text;
using HyperText.Css.Colors;

namespace HyperText.Css.Values;

// An image that consists of a single color: "image(red)".
internal sealed class CssColorImageValue : CssValue
{
    public CssValue Color { get; }

    public CssColorImageValue(CssValue color)
    {
        Color = color;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssColorImageValue(CssColorComputer.Compute(Color, context));
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("image(");
        Color.AppendTo(output);
        output.Append(')');
    }
}
