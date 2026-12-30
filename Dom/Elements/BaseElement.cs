namespace HyperText.Dom.Elements;

public sealed partial class BaseElement
{
    /// <summary>
    /// The address in the <c>href</c> attribute in its absolute form, or its text if that is not an address. A relative
    /// address refers to the address of the document. If the attribute is missing, the value is that address too.
    /// </summary>
    public string Href
    {
        get
        {
            var text = GetAttribute(HtmlAttribute.Href) ?? "";
            return Document.ResolveAddressWithoutBaseElement(text)?.Href ?? text;
        }

        set => SetAttribute(HtmlAttribute.Href, value);
    }
}
