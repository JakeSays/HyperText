// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A dialog box.</summary>
public sealed partial class DialogElement : HtmlElement
{
    /// <summary>Whether the element has the <c>open</c> attribute.</summary>
    public bool IsOpen
    {
        get => HasAttribute(HtmlAttribute.Open);
        set => SetFlag(HtmlAttribute.Open, value);
    }
}
