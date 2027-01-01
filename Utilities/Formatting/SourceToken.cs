using HyperText.Parsing;

namespace HyperText.Utilities.Formatting;

// A piece of markup exactly as it is in the source
internal sealed class SourceToken
{
    public HtmlTokenKind Kind { get; }

    // The name of a tag in small letters. Everything else has an empty one.
    public string Name { get; }

    public string Text { get; }

    public bool IsSelfClosing { get; }

    public SourceToken(HtmlTokenKind kind, string name, string text, bool isSelfClosing)
    {
        Kind = kind;
        Name = name;
        Text = text;
        IsSelfClosing = isSelfClosing;
    }
}
