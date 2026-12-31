// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A style sheet inside of a document.</summary>
public sealed partial class StyleElement : HtmlElement
{
    /// <summary>The <c>media</c> attribute, or an empty string.</summary>
    public string Media
    {
        get => GetAttribute(HtmlAttribute.Media) ?? "";
        set => SetAttribute(HtmlAttribute.Media, value);
    }

    /// <summary>A live view of the words in the <c>blocking</c> attribute.</summary>
    public TokenList Blocking => new(this, HtmlAttributeNames.Blocking, SupportedTokens.Blocking);

    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    internal StyleElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
