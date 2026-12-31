using System.Text;

namespace HyperText.Css.Values;

// The original text of a value. Custom properties always have one. Other properties have one if the
// value contains a function that needs an element, such as "var()".
internal sealed class CssUnparsedValue : CssValue
{
    public string Text { get; }

    // Whether the text contains such a function, so that it has to be replaced first.
    public bool HasReferences { get; }

    // The URI of the style sheet, for relative URIs in the text. It is null if they relate to the
    // document.
    public string? BaseUri { get; }

    public override bool IsIndependent => !HasReferences;

    public CssUnparsedValue(string text, bool hasReferences, string? baseUri = null)
    {
        Text = text;
        HasReferences = hasReferences;
        BaseUri = baseUri;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(Text);
    }
}
