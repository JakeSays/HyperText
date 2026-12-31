using HyperText.Dom;

namespace HyperText.Parsing;

// A start tag as the tree builder needs it, with name objects instead of text. The tree builder
// also creates start tags itself, where the markup lacks a required one.
internal readonly struct HtmlTagToken
{
    public ElementName Name { get; }

    public AttributeSet Attributes { get; }

    public bool IsSelfClosing { get; }

    public HtmlTag Tag => Name.Tag;

    public HtmlTagToken(ElementName name, AttributeSet attributes, bool isSelfClosing)
    {
        Name = name;
        Attributes = attributes;
        IsSelfClosing = isSelfClosing;
    }

    public HtmlTagToken(HtmlTag tag)
    {
        Name = HtmlElementNames.GetElementName(tag);
        Attributes = AttributeSet.Empty;
    }
}
