using System.Text;

namespace HyperText.Css.Values;

// Two colors or images. The color scheme of the element determines which one applies.
internal sealed class CssLightDarkValue : CssValue
{
    public CssValue Light { get; }

    public CssValue Dark { get; }

    public CssLightDarkValue(CssValue light, CssValue dark)
    {
        Light = light;
        Dark = dark;
    }

    // Only images arrive here. The other class computes colors.
    public override CssValue Compute(CssValueContext context)
    {
        var selected = context.IsDark
            ? Dark
            : Light;
        return selected.Compute(context);
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("light-dark(");
        Light.AppendTo(output);
        output.Append(", ");
        Dark.AppendTo(output);
        output.Append(')');
    }
}
