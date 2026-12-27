// TableGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the tool again.

namespace Std.Html.Dom.Elements;

/// <summary>A quotation.</summary>
public sealed partial class QuoteElement : HtmlElement
{
    /// <summary>The absolute address from the <c>cite</c> attribute, or its text if that is not an address.</summary>
    public string Cite
    {
        get => GetAddress(HtmlAttribute.Cite);
        set => SetAttribute(HtmlAttribute.Cite, value);
    }

    internal QuoteElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
