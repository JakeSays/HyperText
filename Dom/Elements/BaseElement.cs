namespace HyperText.Dom.Elements;

public sealed partial class BaseElement
{
    /// <summary>
    /// The URI in the <c>href</c> attribute in its absolute form, or its text if that is not a URI.
    /// A relative URI refers to the URI of the document. If the attribute is missing, the value is
    /// that URI too.
    /// </summary>
    public string Href
    {
        get
        {
            var text = GetAttribute(HtmlAttribute.Href) ?? "";
            return Document.ResolveUriWithoutBaseElement(text)?.Href ?? text;
        }

        set => SetAttribute(HtmlAttribute.Href, value);
    }
}
