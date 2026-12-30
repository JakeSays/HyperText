using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// The place for a new rule, with the space that the format needs around it
internal readonly struct RuleInsertion
{
    // The replaced part of the text. It is empty, or only contains white space.
    public CssSourceRange Range { get; }

    public string Before { get; }

    public string After { get; }

    public RuleInsertion(CssSourceRange range, string before, string after)
    {
        Range = range;
        Before = before;
        After = after;
    }

    public RuleInsertion(int position, string before, string after)
        : this(new CssSourceRange(position, position), before, after)
    {
    }

    public string CreateText(string rule)
    {
        return $"{Before}{rule}{After}";
    }
}
