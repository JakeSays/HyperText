// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>The progress of a task.</summary>
public sealed partial class ProgressElement : HtmlElement
{
    /// <summary>
    /// The number in the <c>max</c> attribute. If this is missing or not valid, the value is 1.
    /// </summary>
    public double Maximum
    {
        get => GetPositiveNumber(HtmlAttribute.Max, 1);
        set => SetPositiveNumber(HtmlAttribute.Max, value);
    }

    internal ProgressElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
