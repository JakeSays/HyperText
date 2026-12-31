// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>
/// An element of HTML. Most elements belong to a class of their own with further properties.
/// </summary>
public partial class HtmlElement : Element
{
    /// <summary>The <c>title</c> attribute, or an empty string.</summary>
    public string Title
    {
        get => GetAttribute(HtmlAttribute.Title) ?? "";
        set => SetAttribute(HtmlAttribute.Title, value);
    }

    /// <summary>The <c>lang</c> attribute, or an empty string.</summary>
    public string Language
    {
        get => GetAttribute(HtmlAttribute.Lang) ?? "";
        set => SetAttribute(HtmlAttribute.Lang, value);
    }

    /// <summary>
    /// The keyword in the <c>dir</c> attribute: <c>ltr</c>, <c>rtl</c> or <c>auto</c>. This is an
    /// empty string if the attribute is missing or has another value.
    /// </summary>
    public string TextDirection
    {
        get => AttributeKeywords.TextDirection.Find(GetAttribute(HtmlAttribute.Dir)) ?? "";
        set => SetAttribute(HtmlAttribute.Dir, value);
    }

    /// <summary>Whether the element has the <c>inert</c> attribute.</summary>
    public bool IsInert
    {
        get => HasAttribute(HtmlAttribute.Inert);
        set => SetFlag(HtmlAttribute.Inert, value);
    }

    /// <summary>The <c>accesskey</c> attribute, or an empty string.</summary>
    public string AccessKey
    {
        get => GetAttribute(HtmlAttribute.Accesskey) ?? "";
        set => SetAttribute(HtmlAttribute.Accesskey, value);
    }

    /// <summary>
    /// The keyword in the <c>popover</c> attribute: <c>auto</c>, <c>manual</c> or <c>hint</c>. This
    /// is null if the attribute is missing, <c>auto</c> if it is empty, and <c>manual</c> if it has
    /// another value.
    /// </summary>
    public string? Popover
    {
        get => AttributeKeywords.Popover.Find(GetAttribute(HtmlAttribute.Popover));
        set => SetOptionalAttribute(HtmlAttribute.Popover, value);
    }

    /// <summary>
    /// The number in the <c>headingoffset</c> attribute, from 0 to 8. If this is missing or not
    /// valid, the value is 0.
    /// </summary>
    public int HeadingOffset
    {
        get => GetClampedInteger(HtmlAttribute.Headingoffset, 0, 0, 8);
        set => SetNonNegativeInteger(HtmlAttribute.Headingoffset, value, 0);
    }

    /// <summary>Whether the element has the <c>headingreset</c> attribute.</summary>
    public bool ResetsHeadingLevels
    {
        get => HasAttribute(HtmlAttribute.Headingreset);
        set => SetFlag(HtmlAttribute.Headingreset, value);
    }

    /// <summary>
    /// The keyword in the <c>enterkeyhint</c> attribute: <c>enter</c>, <c>done</c>, <c>go</c>,
    /// <c>next</c>, <c>previous</c>, <c>search</c> or <c>send</c>. This is an empty string if the
    /// attribute is missing or has another value.
    /// </summary>
    public string EnterKeyHint
    {
        get => AttributeKeywords.EnterKeyHint.Find(GetAttribute(HtmlAttribute.Enterkeyhint)) ?? "";
        set => SetAttribute(HtmlAttribute.Enterkeyhint, value);
    }

    /// <summary>
    /// The keyword in the <c>inputmode</c> attribute: <c>none</c>, <c>text</c>, <c>tel</c>,
    /// <c>url</c>, <c>email</c>, <c>numeric</c>, <c>decimal</c> or <c>search</c>. This is an empty
    /// string if the attribute is missing or has another value.
    /// </summary>
    public string InputMode
    {
        get => AttributeKeywords.InputMode.Find(GetAttribute(HtmlAttribute.Inputmode)) ?? "";
        set => SetAttribute(HtmlAttribute.Inputmode, value);
    }

    /// <summary>Whether the element has the <c>autofocus</c> attribute.</summary>
    public bool HasAutofocus
    {
        get => HasAttribute(HtmlAttribute.Autofocus);
        set => SetFlag(HtmlAttribute.Autofocus, value);
    }

    internal HtmlElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
