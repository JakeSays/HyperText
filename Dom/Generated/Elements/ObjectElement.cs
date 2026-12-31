// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>An external resource, such as an image, a document or content for a plug-in.</summary>
public sealed partial class ObjectElement : FormFieldElement
{
    /// <summary>
    /// The absolute URI from the <c>data</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Data
    {
        get => GetUri(HtmlAttribute.Data);
        set => SetAttribute(HtmlAttribute.Data, value);
    }

    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>The <c>width</c> attribute, or an empty string.</summary>
    public string Width
    {
        get => GetAttribute(HtmlAttribute.Width) ?? "";
        set => SetAttribute(HtmlAttribute.Width, value);
    }

    /// <summary>The <c>height</c> attribute, or an empty string.</summary>
    public string Height
    {
        get => GetAttribute(HtmlAttribute.Height) ?? "";
        set => SetAttribute(HtmlAttribute.Height, value);
    }

    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
    }

    /// <summary>The <c>archive</c> attribute, or an empty string.</summary>
    public string Archive
    {
        get => GetAttribute(HtmlAttribute.Archive) ?? "";
        set => SetAttribute(HtmlAttribute.Archive, value);
    }

    /// <summary>The <c>code</c> attribute, or an empty string.</summary>
    public string Code
    {
        get => GetAttribute(HtmlAttribute.Code) ?? "";
        set => SetAttribute(HtmlAttribute.Code, value);
    }

    /// <summary>Whether the element has the <c>declare</c> attribute.</summary>
    public bool IsDeclaration
    {
        get => HasAttribute(HtmlAttribute.Declare);
        set => SetFlag(HtmlAttribute.Declare, value);
    }

    /// <summary>
    /// The number in the <c>hspace</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int HorizontalSpace
    {
        get => GetNonNegativeInteger(HtmlAttribute.Hspace, 0);
        set => SetNonNegativeInteger(HtmlAttribute.Hspace, value, 0);
    }

    /// <summary>The <c>standby</c> attribute, or an empty string.</summary>
    public string Standby
    {
        get => GetAttribute(HtmlAttribute.Standby) ?? "";
        set => SetAttribute(HtmlAttribute.Standby, value);
    }

    /// <summary>
    /// The number in the <c>vspace</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int VerticalSpace
    {
        get => GetNonNegativeInteger(HtmlAttribute.Vspace, 0);
        set => SetNonNegativeInteger(HtmlAttribute.Vspace, value, 0);
    }

    /// <summary>
    /// The absolute URI from the <c>codebase</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string CodeBase
    {
        get => GetUri(HtmlAttribute.Codebase);
        set => SetAttribute(HtmlAttribute.Codebase, value);
    }

    /// <summary>The <c>codetype</c> attribute, or an empty string.</summary>
    public string CodeType
    {
        get => GetAttribute(HtmlAttribute.Codetype) ?? "";
        set => SetAttribute(HtmlAttribute.Codetype, value);
    }

    /// <summary>The <c>usemap</c> attribute, or an empty string.</summary>
    public string MapReference
    {
        get => GetAttribute(HtmlAttribute.Usemap) ?? "";
        set => SetAttribute(HtmlAttribute.Usemap, value);
    }

    /// <summary>The <c>border</c> attribute, or an empty string.</summary>
    public string Border
    {
        get => GetAttribute(HtmlAttribute.Border) ?? "";
        set => SetAttribute(HtmlAttribute.Border, value);
    }

    internal ObjectElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
