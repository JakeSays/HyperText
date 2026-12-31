// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A form field for text with several lines.</summary>
public sealed partial class TextAreaElement : TextFieldElement
{
    /// <summary>
    /// The number in the <c>cols</c> attribute. If this is missing or not valid, the value is 20.
    /// </summary>
    public int Columns
    {
        get => GetPositiveInteger(HtmlAttribute.Cols, 20);
        set => SetPositiveInteger(HtmlAttribute.Cols, value, 20);
    }

    /// <summary>The <c>dirname</c> attribute, or an empty string.</summary>
    public string DirectionName
    {
        get => GetAttribute(HtmlAttribute.Dirname) ?? "";
        set => SetAttribute(HtmlAttribute.Dirname, value);
    }

    /// <summary>Whether the element has the <c>disabled</c> attribute.</summary>
    public bool IsDisabled
    {
        get => HasAttribute(HtmlAttribute.Disabled);
        set => SetFlag(HtmlAttribute.Disabled, value);
    }

    /// <summary>
    /// The number in the <c>maxlength</c> attribute. If this is missing or not valid, the value is
    /// -1.
    /// </summary>
    public int MaximumLength
    {
        get => GetNonNegativeInteger(HtmlAttribute.Maxlength, -1);
        set => SetLength(HtmlAttribute.Maxlength, value);
    }

    /// <summary>
    /// The number in the <c>minlength</c> attribute. If this is missing or not valid, the value is
    /// -1.
    /// </summary>
    public int MinimumLength
    {
        get => GetNonNegativeInteger(HtmlAttribute.Minlength, -1);
        set => SetLength(HtmlAttribute.Minlength, value);
    }

    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>The <c>placeholder</c> attribute, or an empty string.</summary>
    public string Placeholder
    {
        get => GetAttribute(HtmlAttribute.Placeholder) ?? "";
        set => SetAttribute(HtmlAttribute.Placeholder, value);
    }

    /// <summary>Whether the element has the <c>readonly</c> attribute.</summary>
    public bool IsReadOnly
    {
        get => HasAttribute(HtmlAttribute.Readonly);
        set => SetFlag(HtmlAttribute.Readonly, value);
    }

    /// <summary>Whether the element has the <c>required</c> attribute.</summary>
    public bool IsRequired
    {
        get => HasAttribute(HtmlAttribute.Required);
        set => SetFlag(HtmlAttribute.Required, value);
    }

    /// <summary>
    /// The number in the <c>rows</c> attribute. If this is missing or not valid, the value is 2.
    /// </summary>
    public int Rows
    {
        get => GetPositiveInteger(HtmlAttribute.Rows, 2);
        set => SetPositiveInteger(HtmlAttribute.Rows, value, 2);
    }

    /// <summary>The <c>wrap</c> attribute, or an empty string.</summary>
    public string Wrap
    {
        get => GetAttribute(HtmlAttribute.Wrap) ?? "";
        set => SetAttribute(HtmlAttribute.Wrap, value);
    }

    internal TextAreaElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
