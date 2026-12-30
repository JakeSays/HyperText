namespace HyperText.Style.CustomProperties;

// The text of a custom property after all functions such as "var()" were replaced.
internal sealed class SubstitutedText
{
    public string Text { get; }

    // Whether a part of the text comes from an attribute. Such a text must not become a part of an address, because this would
    // send the content of the document to a server.
    public bool HasAttributeText { get; }

    public SubstitutedText(string text, bool hasAttributeText)
    {
        Text = text;
        HasAttributeText = hasAttributeText;
    }
}
