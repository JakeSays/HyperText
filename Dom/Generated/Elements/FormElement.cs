// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A form with fields.</summary>
public sealed partial class FormElement : HtmlElement
{
    /// <summary>The <c>accept-charset</c> attribute, or an empty string.</summary>
    public string AcceptedEncodings
    {
        get => GetAttribute(HtmlAttribute.AcceptCharset) ?? "";
        set => SetAttribute(HtmlAttribute.AcceptCharset, value);
    }

    /// <summary>
    /// The keyword in the <c>autocomplete</c> attribute: <c>on</c> or <c>off</c>. This is <c>on</c>
    /// if the attribute is missing or has another value.
    /// </summary>
    public string Autocomplete
    {
        get => AttributeKeywords.FormAutocomplete.Find(GetAttribute(HtmlAttribute.Autocomplete)) ?? "";
        set => SetAttribute(HtmlAttribute.Autocomplete, value);
    }

    /// <summary>
    /// The keyword in the <c>enctype</c> attribute: <c>application/x-www-form-urlencoded</c>,
    /// <c>multipart/form-data</c> or <c>text/plain</c>. This is
    /// <c>application/x-www-form-urlencoded</c> if the attribute is missing or has another value.
    /// </summary>
    public string Enctype
    {
        get => AttributeKeywords.FormEncoding.Find(GetAttribute(HtmlAttribute.Enctype)) ?? "";
        set => SetAttribute(HtmlAttribute.Enctype, value);
    }

    /// <summary>
    /// The keyword in the <c>enctype</c> attribute: <c>application/x-www-form-urlencoded</c>,
    /// <c>multipart/form-data</c> or <c>text/plain</c>. This is
    /// <c>application/x-www-form-urlencoded</c> if the attribute is missing or has another value.
    /// </summary>
    public string Encoding
    {
        get => AttributeKeywords.FormEncoding.Find(GetAttribute(HtmlAttribute.Enctype)) ?? "";
        set => SetAttribute(HtmlAttribute.Enctype, value);
    }

    /// <summary>
    /// The keyword in the <c>method</c> attribute: <c>get</c>, <c>post</c> or <c>dialog</c>. This
    /// is <c>get</c> if the attribute is missing or has another value.
    /// </summary>
    public string Method
    {
        get => AttributeKeywords.FormMethod.Find(GetAttribute(HtmlAttribute.Method)) ?? "";
        set => SetAttribute(HtmlAttribute.Method, value);
    }

    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>Whether the element has the <c>novalidate</c> attribute.</summary>
    public bool SkipsValidation
    {
        get => HasAttribute(HtmlAttribute.Novalidate);
        set => SetFlag(HtmlAttribute.Novalidate, value);
    }

    /// <summary>The <c>target</c> attribute, or an empty string.</summary>
    public string Target
    {
        get => GetAttribute(HtmlAttribute.Target) ?? "";
        set => SetAttribute(HtmlAttribute.Target, value);
    }

    /// <summary>The <c>rel</c> attribute, or an empty string.</summary>
    public string Relation
    {
        get => GetAttribute(HtmlAttribute.Rel) ?? "";
        set => SetAttribute(HtmlAttribute.Rel, value);
    }

    /// <summary>A live view of the words in the <c>rel</c> attribute.</summary>
    public TokenList RelationList => new(this, HtmlAttributeNames.Rel, SupportedTokens.HyperlinkRelations);

    internal FormElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
