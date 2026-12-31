// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A part that opens when the user clicks its summary.</summary>
public sealed partial class DetailsElement : HtmlElement
{
    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>Whether the element has the <c>open</c> attribute.</summary>
    public bool IsOpen
    {
        get => HasAttribute(HtmlAttribute.Open);
        set => SetFlag(HtmlAttribute.Open, value);
    }
}
