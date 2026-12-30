using System.Text;

namespace HyperText.Css.Values;

// A part of a font that the theme of the host defines, for example with "font: menu".
internal sealed class CssSystemFontValue : CssValue
{
    public CssValueKeyword Font { get; }

    public CssSystemFontValue(CssValueKeyword font)
    {
        Font = font;
    }

    // Browsers do not show a value here, because only the shorthand has a text.
    public override void AppendTo(StringBuilder output)
    {
    }
}
