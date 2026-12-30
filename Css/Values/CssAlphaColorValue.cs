using System.Text;
using HyperText.Css.Colors;

namespace HyperText.Css.Values;

// Another color with a different transparency: "alpha(from red / 50%)".
internal sealed class CssAlphaColorValue : CssValue
{
    public CssValue Origin { get; }

    public CssValue Alpha { get; }

    public override bool IsIndependent => Origin.IsIndependent && Alpha.IsIndependent;

    public CssAlphaColorValue(CssValue origin, CssValue alpha)
    {
        Origin = origin;
        Alpha = alpha;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return CssColorComputer.Compute(this, context);
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("alpha(from ");
        Origin.AppendTo(output);
        output.Append(" / ");
        Alpha.AppendTo(output);
        output.Append(')');
    }
}
