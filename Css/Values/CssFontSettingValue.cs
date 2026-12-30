using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A feature or an axis of a font, such as "'smcp' 1" or "'wght' 650".
internal sealed class CssFontSettingValue : CssValue
{
    // The name with four characters.
    public string Tag { get; }

    public CssValue Value { get; }

    // Whether this is an axis. The text of a feature does not contain the number 1.
    public bool IsVariation { get; }

    public CssFontSettingValue(string tag, CssValue value, bool isVariation)
    {
        Tag = tag;
        Value = value;
        IsVariation = isVariation;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssFontSettingValue(Tag, Value.Compute(context), IsVariation);
    }

    public override void AppendTo(StringBuilder output)
    {
        CssTextFormat.AppendString(output, Tag);
        if (IsVariation || Value is not CssNumericValue { Number: 1 })
        {
            output.Append(' ');
            Value.AppendTo(output);
        }
    }
}
