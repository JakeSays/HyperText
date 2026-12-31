using System.Text;
using HyperText.Css.Colors;

namespace HyperText.Css.Values;

// A keyword such as "auto". There is only one object for each keyword.
internal sealed class CssKeywordValue : CssValue
{
    private static readonly CssKeywordValue?[] Values = new CssKeywordValue?[CssValueKeywords.Count];

    public CssValueKeyword Keyword { get; }

    private CssKeywordValue(CssValueKeyword keyword)
    {
        Keyword = keyword;
    }

    // Two threads can create the same value at the same time, so the keywords have to be compared
    // and not the objects.
    public static CssKeywordValue Create(CssValueKeyword keyword)
    {
        return Values[(int)keyword] ??= new CssKeywordValue(keyword);
    }

    // Only the names of colors have another computed value.
    public override CssValue Compute(CssValueContext context)
    {
        return CssColorKeywords.IsColor(Keyword)
            ? CssColorComputer.Compute(this, context)
            : this;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(CssValueKeywords.GetText(Keyword));
    }
}
