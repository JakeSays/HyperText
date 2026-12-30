using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// Replaces a part of a text. An empty range inserts something.
internal readonly struct TextEdit
{
    public CssSourceRange Range { get; }

    public string Text { get; }

    public TextEdit(CssSourceRange range, string text)
    {
        Range = range;
        Text = text;
    }
}
