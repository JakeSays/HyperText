using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// A rule directly in a style sheet, with its place there. Each one can have a text of its own, so a
// change does not concern the others.
internal readonly struct SheetRule
{
    public ParsedRule Rule { get; }

    // In the current text of the style sheet
    public CssSourceRange Range { get; }

    public SheetRule(ParsedRule rule, int start)
    {
        Rule = rule;
        Range = new CssSourceRange(start, start + rule.Node.Range.End - rule.Node.Range.Start);
    }

    public SheetRule Move(int distance)
    {
        return new SheetRule(Rule, Range.Start + distance);
    }
}
