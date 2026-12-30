using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// A part of a style sheet. Rules never change after the parser created them.
internal abstract class CssRule
{
    // The place in the text, from the first character to the one after the last.
    public CssSourceRange Range { get; }

    protected CssRule(CssSourceRange range)
    {
        Range = range;
    }
}
