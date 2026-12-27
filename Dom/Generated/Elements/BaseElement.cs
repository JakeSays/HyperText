// TableGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the tool again.

namespace Std.Html.Dom.Elements;

/// <summary>The address that relative addresses refer to, and the usual target of links.</summary>
public sealed partial class BaseElement : HtmlElement
{
    /// <summary>The <c>target</c> attribute, or an empty string.</summary>
    public string Target
    {
        get => GetAttribute(HtmlAttribute.Target) ?? "";
        set => SetAttribute(HtmlAttribute.Target, value);
    }

    internal BaseElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
