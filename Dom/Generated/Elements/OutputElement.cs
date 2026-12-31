// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>The result of a calculation.</summary>
public sealed partial class OutputElement : FormFieldElement
{
    /// <summary>A live view of the words in the <c>for</c> attribute.</summary>
    public TokenList For => new(this, HtmlAttributeNames.For);

    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    internal OutputElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
