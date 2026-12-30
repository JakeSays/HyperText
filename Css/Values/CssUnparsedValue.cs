using System.Text;

namespace HyperText.Css.Values;

// The original text of a value. Custom properties always have one. Other properties have one if the value contains a function
// that needs an element, such as "var()".
internal sealed class CssUnparsedValue : CssValue
{
    public string Text { get; }

    // Whether the text contains such a function, so that it has to be replaced first.
    public bool HasReferences { get; }

    // The address of the style sheet, for relative addresses in the text. It is null if they relate to the document.
    public string? BaseAddress { get; }

    public override bool IsIndependent => !HasReferences;

    public CssUnparsedValue(string text, bool hasReferences, string? baseAddress = null)
    {
        Text = text;
        HasReferences = hasReferences;
        BaseAddress = baseAddress;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(Text);
    }
}
