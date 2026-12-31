// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A line break.</summary>
public sealed partial class LineBreakElement : HtmlElement
{
    /// <summary>The <c>clear</c> attribute, or an empty string.</summary>
    public string Clear
    {
        get => GetAttribute(HtmlAttribute.Clear) ?? "";
        set => SetAttribute(HtmlAttribute.Clear, value);
    }

    internal LineBreakElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
