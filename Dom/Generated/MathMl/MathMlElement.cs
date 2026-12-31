// CodeGenerator produced this file from mathml-core.idl and ElementClasses.txt. Change them and run
// the tool again.

namespace HyperText.Dom.MathMl;

/// <summary>An element of MathML, the language for formulas.</summary>
public partial class MathMlElement : Element
{
    /// <summary>Whether the element has the <c>autofocus</c> attribute.</summary>
    public bool HasAutofocus
    {
        get => HasAttribute(HtmlAttribute.Autofocus);
        set => SetFlag(HtmlAttribute.Autofocus, value);
    }

    internal MathMlElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
