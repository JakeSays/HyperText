using System.Text;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Values;

internal sealed class CssStringValue : CssValue
{
    public string Text { get; }

    public CssStringValue(string text)
    {
        Text = text;
    }

    public override void AppendTo(StringBuilder output)
    {
        CssTextFormat.AppendString(output, Text);
    }
}
