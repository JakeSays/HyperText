using System.Globalization;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// The time of a step in an animation, or a place in a part of a timeline, such as "entry 25%".
internal readonly struct CssKeyframeOffset
{
    // The part of the timeline. It is null for the whole animation.
    public CssValueKeyword? RangeName { get; }

    // From 0 to 100, or any number if there is a range.
    public double Percentage { get; }

    public CssKeyframeOffset(CssValueKeyword? rangeName, double percentage)
    {
        RangeName = rangeName;
        Percentage = percentage;
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        if (RangeName is { } name)
        {
            output.Append(CultureInfo.InvariantCulture, $"{CssValueKeywords.GetText(name)} ");
        }

        CssNumberFormat.AppendRounded(output, Percentage, CssNumberFormat.UsualDigitCount);
        return output.Append('%').ToString();
    }
}
