using System.Globalization;
using System.Text;

namespace HyperText.Css.Values;

// The characters that a font is for, such as "U+0-7F".
internal sealed class CssUnicodeRangeValue : CssValue
{
    public int First { get; }

    public int Last { get; }

    public CssUnicodeRangeValue(int first, int last)
    {
        First = first;
        Last = last;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(CultureInfo.InvariantCulture, $"U+{First:X}");
        if (First != Last)
        {
            output.Append(CultureInfo.InvariantCulture, $"-{Last:X}");
        }
    }
}
