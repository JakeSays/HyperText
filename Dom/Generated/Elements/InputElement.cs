// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A form field. Its type decides what it looks like.</summary>
public sealed partial class InputElement : TextFieldElement
{
    /// <summary>The <c>accept</c> attribute, or an empty string.</summary>
    public string AcceptedTypes
    {
        get => GetAttribute(HtmlAttribute.Accept) ?? "";
        set => SetAttribute(HtmlAttribute.Accept, value);
    }

    /// <summary>Whether the element has the <c>alpha</c> attribute.</summary>
    public bool AllowsTransparency
    {
        get => HasAttribute(HtmlAttribute.Alpha);
        set => SetFlag(HtmlAttribute.Alpha, value);
    }

    /// <summary>The <c>alt</c> attribute, or an empty string.</summary>
    public string AlternativeText
    {
        get => GetAttribute(HtmlAttribute.Alt) ?? "";
        set => SetAttribute(HtmlAttribute.Alt, value);
    }

    /// <summary>Whether the element has the <c>checked</c> attribute.</summary>
    public bool IsCheckedByDefault
    {
        get => HasAttribute(HtmlAttribute.Checked);
        set => SetFlag(HtmlAttribute.Checked, value);
    }

    /// <summary>
    /// The keyword in the <c>colorspace</c> attribute: <c>limited-srgb</c> or <c>display-p3</c>.
    /// This is <c>limited-srgb</c> if the attribute is missing or has another value.
    /// </summary>
    public string ColorSpace
    {
        get => AttributeKeywords.InputColorSpace.Find(GetAttribute(HtmlAttribute.Colorspace)) ?? "";
        set => SetAttribute(HtmlAttribute.Colorspace, value);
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

    /// <summary>The <c>max</c> attribute, or an empty string.</summary>
    public string Maximum
    {
        get => GetAttribute(HtmlAttribute.Max) ?? "";
        set => SetAttribute(HtmlAttribute.Max, value);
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

    /// <summary>The <c>min</c> attribute, or an empty string.</summary>
    public string Minimum
    {
        get => GetAttribute(HtmlAttribute.Min) ?? "";
        set => SetAttribute(HtmlAttribute.Min, value);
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

    /// <summary>The <c>pattern</c> attribute, or an empty string.</summary>
    public string Pattern
    {
        get => GetAttribute(HtmlAttribute.Pattern) ?? "";
        set => SetAttribute(HtmlAttribute.Pattern, value);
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
    /// The number in the <c>size</c> attribute. If this is missing or not valid, the value is 20.
    /// </summary>
    public int Size
    {
        get => GetPositiveInteger(HtmlAttribute.Size, 20);
        set => SetSize(HtmlAttribute.Size, value);
    }

    /// <summary>
    /// The absolute URI from the <c>src</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Source
    {
        get => GetUri(HtmlAttribute.Src);
        set => SetAttribute(HtmlAttribute.Src, value);
    }

    /// <summary>The <c>step</c> attribute, or an empty string.</summary>
    public string Step
    {
        get => GetAttribute(HtmlAttribute.Step) ?? "";
        set => SetAttribute(HtmlAttribute.Step, value);
    }

    /// <summary>
    /// The keyword in the <c>type</c> attribute: <c>hidden</c>, <c>text</c>, <c>search</c>,
    /// <c>tel</c>, <c>url</c>, <c>email</c>, <c>password</c>, <c>date</c>, <c>month</c>,
    /// <c>week</c>, <c>time</c>, <c>datetime-local</c>, <c>number</c>, <c>range</c>, <c>color</c>,
    /// <c>checkbox</c>, <c>radio</c>, <c>file</c>, <c>submit</c>, <c>image</c>, <c>reset</c> or
    /// <c>button</c>. This is <c>text</c> if the attribute is missing or has another value.
    /// </summary>
    public string Type
    {
        get => AttributeKeywords.InputType.Find(GetAttribute(HtmlAttribute.Type)) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    /// <summary>The <c>value</c> attribute, or an empty string.</summary>
    public string DefaultValue
    {
        get => GetAttribute(HtmlAttribute.Value) ?? "";
        set => SetAttribute(HtmlAttribute.Value, value);
    }

    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
    }

    /// <summary>The <c>usemap</c> attribute, or an empty string.</summary>
    public string MapReference
    {
        get => GetAttribute(HtmlAttribute.Usemap) ?? "";
        set => SetAttribute(HtmlAttribute.Usemap, value);
    }

    /// <summary>
    /// The number in the <c>hspace</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int HorizontalSpace
    {
        get => GetNonNegativeInteger(HtmlAttribute.Hspace, 0);
        set => SetNonNegativeInteger(HtmlAttribute.Hspace, value, 0);
    }

    /// <summary>
    /// The number in the <c>vspace</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int VerticalSpace
    {
        get => GetNonNegativeInteger(HtmlAttribute.Vspace, 0);
        set => SetNonNegativeInteger(HtmlAttribute.Vspace, value, 0);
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
}
