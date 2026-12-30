using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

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
