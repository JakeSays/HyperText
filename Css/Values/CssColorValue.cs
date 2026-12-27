using System.Text;
using Std.Html.Css.Colors;

namespace Std.Html.Css.Values;

// A color whose numbers are all known. Keywords such as "red" stay keywords.
internal sealed class CssColorValue : CssValue
{
    public CssColor Color { get; }

    public CssColorValue(CssColor color)
    {
        Color = color;
    }

    public override void AppendTo(StringBuilder output)
    {
        Color.AppendTo(output);
    }
}
