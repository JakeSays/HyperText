// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>The outermost element of an HTML document.</summary>
public sealed partial class RootElement : HtmlElement
{
    /// <summary>The <c>version</c> attribute, or an empty string.</summary>
    public string Version
    {
        get => GetAttribute(HtmlAttribute.Version) ?? "";
        set => SetAttribute(HtmlAttribute.Version, value);
    }

    internal RootElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
