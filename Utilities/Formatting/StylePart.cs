namespace HyperText.Utilities.Formatting;

// A piece of a style sheet exactly as it is in the source
internal sealed class StylePart
{
    public StylePartKind Kind { get; }

    public string Text { get; }

    public StylePart(StylePartKind kind, string text)
    {
        Kind = kind;
        Text = text;
    }
}
