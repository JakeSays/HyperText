// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A list of options to choose from.</summary>
public sealed partial class SelectElement : FormFieldElement
{
    /// <summary>Whether the element has the <c>disabled</c> attribute.</summary>
    public bool IsDisabled
    {
        get => HasAttribute(HtmlAttribute.Disabled);
        set => SetFlag(HtmlAttribute.Disabled, value);
    }

    /// <summary>Whether the element has the <c>multiple</c> attribute.</summary>
    public bool IsMultiple
    {
        get => HasAttribute(HtmlAttribute.Multiple);
        set => SetFlag(HtmlAttribute.Multiple, value);
    }

    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>Whether the element has the <c>required</c> attribute.</summary>
    public bool IsRequired
    {
        get => HasAttribute(HtmlAttribute.Required);
        set => SetFlag(HtmlAttribute.Required, value);
    }

    /// <summary>
    /// The number in the <c>size</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int Size
    {
        get => GetNonNegativeInteger(HtmlAttribute.Size, 0);
        set => SetNonNegativeInteger(HtmlAttribute.Size, value, 0);
    }
}
