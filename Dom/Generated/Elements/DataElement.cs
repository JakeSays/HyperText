// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>Content with a form for programs.</summary>
public sealed partial class DataElement : HtmlElement
{
    /// <summary>The <c>value</c> attribute, or an empty string.</summary>
    public string Value
    {
        get => GetAttribute(HtmlAttribute.Value) ?? "";
        set => SetAttribute(HtmlAttribute.Value, value);
    }

    internal DataElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
