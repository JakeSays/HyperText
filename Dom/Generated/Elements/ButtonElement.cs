// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A button.</summary>
public sealed partial class ButtonElement : FormFieldElement
{
    /// <summary>The element that the <c>commandfor</c> attribute refers to, or null.</summary>
    public Element? CommandForElement
    {
        get => GetReference(HtmlAttribute.Commandfor);
        set => SetReference(HtmlAttribute.Commandfor, value);
    }

    /// <summary>Whether the element has the <c>disabled</c> attribute.</summary>
    public bool IsDisabled
    {
        get => HasAttribute(HtmlAttribute.Disabled);
        set => SetFlag(HtmlAttribute.Disabled, value);
    }

    /// <summary>
    /// The keyword in the <c>formenctype</c> attribute: <c>application/x-www-form-urlencoded</c>,
    /// <c>multipart/form-data</c> or <c>text/plain</c>. This is an empty string if the attribute is
    /// missing, and <c>application/x-www-form-urlencoded</c> if it has another value.
    /// </summary>
    public string FormEnctype
    {
        get => AttributeKeywords.SubmitterEncoding.Find(GetAttribute(HtmlAttribute.Formenctype)) ?? "";
        set => SetAttribute(HtmlAttribute.Formenctype, value);
    }

    /// <summary>
    /// The keyword in the <c>formmethod</c> attribute: <c>get</c>, <c>post</c> or <c>dialog</c>.
    /// This is an empty string if the attribute is missing, and <c>get</c> if it has another value.
    /// </summary>
    public string FormMethod
    {
        get => AttributeKeywords.SubmitterMethod.Find(GetAttribute(HtmlAttribute.Formmethod)) ?? "";
        set => SetAttribute(HtmlAttribute.Formmethod, value);
    }

    /// <summary>Whether the element has the <c>formnovalidate</c> attribute.</summary>
    public bool SkipsFormValidation
    {
        get => HasAttribute(HtmlAttribute.Formnovalidate);
        set => SetFlag(HtmlAttribute.Formnovalidate, value);
    }

    /// <summary>The <c>formtarget</c> attribute, or an empty string.</summary>
    public string FormTarget
    {
        get => GetAttribute(HtmlAttribute.Formtarget) ?? "";
        set => SetAttribute(HtmlAttribute.Formtarget, value);
    }

    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>The <c>value</c> attribute, or an empty string.</summary>
    public string Value
    {
        get => GetAttribute(HtmlAttribute.Value) ?? "";
        set => SetAttribute(HtmlAttribute.Value, value);
    }

    /// <summary>The element that the <c>popovertarget</c> attribute refers to, or null.</summary>
    public Element? PopoverTargetElement
    {
        get => GetReference(HtmlAttribute.Popovertarget);
        set => SetReference(HtmlAttribute.Popovertarget, value);
    }

    /// <summary>
    /// The keyword in the <c>popovertargetaction</c> attribute: <c>toggle</c>, <c>show</c> or
    /// <c>hide</c>. This is <c>toggle</c> if the attribute is missing or has another value.
    /// </summary>
    public string PopoverTargetAction
    {
        get => AttributeKeywords.PopoverTargetAction.Find(GetAttribute(HtmlAttribute.Popovertargetaction)) ?? "";
        set => SetAttribute(HtmlAttribute.Popovertargetaction, value);
    }

    internal ButtonElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
