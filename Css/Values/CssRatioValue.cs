using System.Text;

namespace HyperText.Css.Values;

// The relation between a width and a height, such as "16 / 9".
internal sealed class CssRatioValue : CssValue
{
    public CssValue Width { get; }

    public CssValue Height { get; }

    public CssRatioValue(CssValue width, CssValue height)
    {
        Width = width;
        Height = height;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssRatioValue(Width.Compute(context), Height.Compute(context));
    }

    public override void AppendTo(StringBuilder output)
    {
        Width.AppendTo(output);
        output.Append(" / ");
        Height.AppendTo(output);
    }
}
