// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A quotation.</summary>
public sealed partial class QuoteElement : HtmlElement
{
    /// <summary>
    /// The absolute URI from the <c>cite</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Cite
    {
        get => GetUri(HtmlAttribute.Cite);
        set => SetAttribute(HtmlAttribute.Cite, value);
    }

    internal QuoteElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
