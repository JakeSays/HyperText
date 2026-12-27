// TableGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the tool again.

namespace Std.Html.Dom.Elements;

/// <summary>Text that was inserted or deleted.</summary>
public sealed partial class ModificationElement : HtmlElement
{
    /// <summary>The absolute address from the <c>cite</c> attribute, or its text if that is not an address.</summary>
    public string Cite
    {
        get => GetAddress(HtmlAttribute.Cite);
        set => SetAttribute(HtmlAttribute.Cite, value);
    }

    /// <summary>The <c>datetime</c> attribute, or an empty string.</summary>
    public string DateTime
    {
        get => GetAttribute(HtmlAttribute.Datetime) ?? "";
        set => SetAttribute(HtmlAttribute.Datetime, value);
    }

    internal ModificationElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
