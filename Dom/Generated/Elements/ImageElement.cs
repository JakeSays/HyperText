// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>An image.</summary>
public sealed partial class ImageElement : HtmlElement
{
    /// <summary>The <c>alt</c> attribute, or an empty string.</summary>
    public string AlternativeText
    {
        get => GetAttribute(HtmlAttribute.Alt) ?? "";
        set => SetAttribute(HtmlAttribute.Alt, value);
    }

    /// <summary>
    /// The absolute URI from the <c>src</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Source
    {
        get => GetUri(HtmlAttribute.Src);
        set => SetAttribute(HtmlAttribute.Src, value);
    }

    /// <summary>The <c>srcset</c> attribute, or an empty string.</summary>
    public string SourceSet
    {
        get => GetAttribute(HtmlAttribute.Srcset) ?? "";
        set => SetAttribute(HtmlAttribute.Srcset, value);
    }

    /// <summary>The <c>sizes</c> attribute, or an empty string.</summary>
    public string Sizes
    {
        get => GetAttribute(HtmlAttribute.Sizes) ?? "";
        set => SetAttribute(HtmlAttribute.Sizes, value);
    }

    /// <summary>
    /// The keyword in the <c>crossorigin</c> attribute: <c>anonymous</c> or <c>use-credentials</c>.
    /// This is null if the attribute is missing, and <c>anonymous</c> if it has another value.
    /// </summary>
    public string? CrossOrigin
    {
        get => AttributeKeywords.CrossOrigin.Find(GetAttribute(HtmlAttribute.Crossorigin));
        set => SetOptionalAttribute(HtmlAttribute.Crossorigin, value);
    }

    /// <summary>The <c>usemap</c> attribute, or an empty string.</summary>
    public string MapReference
    {
        get => GetAttribute(HtmlAttribute.Usemap) ?? "";
        set => SetAttribute(HtmlAttribute.Usemap, value);
    }

    /// <summary>Whether the element has the <c>ismap</c> attribute.</summary>
    public bool IsServerSideMap
    {
        get => HasAttribute(HtmlAttribute.Ismap);
        set => SetFlag(HtmlAttribute.Ismap, value);
    }

    /// <summary>Whether the element has the <c>controls</c> attribute.</summary>
    public bool HasControls
    {
        get => HasAttribute(HtmlAttribute.Controls);
        set => SetFlag(HtmlAttribute.Controls, value);
    }

    /// <summary>
    /// The keyword in the <c>referrerpolicy</c> attribute: <c>no-referrer</c>,
    /// <c>no-referrer-when-downgrade</c>, <c>same-origin</c>, <c>origin</c>, <c>strict-origin</c>,
    /// <c>origin-when-cross-origin</c>, <c>strict-origin-when-cross-origin</c> or
    /// <c>unsafe-url</c>. This is an empty string if the attribute is missing or has another value.
    /// </summary>
    public string ReferrerPolicy
    {
        get => AttributeKeywords.ReferrerPolicy.Find(GetAttribute(HtmlAttribute.Referrerpolicy)) ?? "";
        set => SetAttribute(HtmlAttribute.Referrerpolicy, value);
    }

    /// <summary>
    /// The keyword in the <c>decoding</c> attribute: <c>sync</c>, <c>async</c> or <c>auto</c>. This
    /// is <c>auto</c> if the attribute is missing or has another value.
    /// </summary>
    public string Decoding
    {
        get => AttributeKeywords.ImageDecoding.Find(GetAttribute(HtmlAttribute.Decoding)) ?? "";
        set => SetAttribute(HtmlAttribute.Decoding, value);
    }

    /// <summary>
    /// The keyword in the <c>loading</c> attribute: <c>lazy</c> or <c>eager</c>. This is
    /// <c>eager</c> if the attribute is missing or has another value.
    /// </summary>
    public string Loading
    {
        get => AttributeKeywords.Loading.Find(GetAttribute(HtmlAttribute.Loading)) ?? "";
        set => SetAttribute(HtmlAttribute.Loading, value);
    }

    /// <summary>
    /// The keyword in the <c>fetchpriority</c> attribute: <c>high</c>, <c>low</c> or <c>auto</c>.
    /// This is <c>auto</c> if the attribute is missing or has another value.
    /// </summary>
    public string FetchPriority
    {
        get => AttributeKeywords.FetchPriority.Find(GetAttribute(HtmlAttribute.Fetchpriority)) ?? "";
        set => SetAttribute(HtmlAttribute.Fetchpriority, value);
    }

    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>
    /// The absolute URI from the <c>lowsrc</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string LowResolutionSource
    {
        get => GetUri(HtmlAttribute.Lowsrc);
        set => SetAttribute(HtmlAttribute.Lowsrc, value);
    }

    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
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

    /// <summary>
    /// The absolute URI from the <c>longdesc</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string LongDescription
    {
        get => GetUri(HtmlAttribute.Longdesc);
        set => SetAttribute(HtmlAttribute.Longdesc, value);
    }

    /// <summary>The <c>border</c> attribute, or an empty string.</summary>
    public string Border
    {
        get => GetAttribute(HtmlAttribute.Border) ?? "";
        set => SetAttribute(HtmlAttribute.Border, value);
    }

    internal ImageElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
