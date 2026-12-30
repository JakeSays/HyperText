using System.Text;

namespace HyperText.Css.Values;

// How an image repeats in both directions.
internal sealed class CssRepeatValue : CssValue
{
    public CssValueKeyword Horizontal { get; }

    public CssValueKeyword Vertical { get; }

    public CssRepeatValue(CssValueKeyword horizontal, CssValueKeyword vertical)
    {
        Horizontal = horizontal;
        Vertical = vertical;
    }

    public override void AppendTo(StringBuilder output)
    {
        if (Horizontal == Vertical)
        {
            output.Append(CssValueKeywords.GetText(Horizontal));
            return;
        }

        // The usual combinations have a word of their own.
        switch (Horizontal, Vertical)
        {
            case (CssValueKeyword.Repeat, CssValueKeyword.NoRepeat):
                output.Append("repeat-x");
                break;
            case (CssValueKeyword.NoRepeat, CssValueKeyword.Repeat):
                output.Append("repeat-y");
                break;
            default:
                output.Append(CssValueKeywords.GetText(Horizontal)).Append(' ').Append(CssValueKeywords.GetText(Vertical));
                break;
        }
    }
}
