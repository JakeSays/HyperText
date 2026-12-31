// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A date or time with a form for programs.</summary>
public sealed partial class TimeElement : HtmlElement
{
    /// <summary>The <c>datetime</c> attribute, or an empty string.</summary>
    public string DateTime
    {
        get => GetAttribute(HtmlAttribute.Datetime) ?? "";
        set => SetAttribute(HtmlAttribute.Datetime, value);
    }

    internal TimeElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
