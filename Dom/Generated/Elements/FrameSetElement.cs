// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>An arrangement of frames, which old documents have in place of a body.</summary>
public sealed partial class FrameSetElement : HtmlElement
{
    /// <summary>The <c>cols</c> attribute, or an empty string.</summary>
    public string Columns
    {
        get => GetAttribute(HtmlAttribute.Cols) ?? "";
        set => SetAttribute(HtmlAttribute.Cols, value);
    }

    /// <summary>The <c>rows</c> attribute, or an empty string.</summary>
    public string Rows
    {
        get => GetAttribute(HtmlAttribute.Rows) ?? "";
        set => SetAttribute(HtmlAttribute.Rows, value);
    }

    internal FrameSetElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
