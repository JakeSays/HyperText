using HyperText.Css.Rules;
using HyperText.Dom;

namespace HyperText.Style.Rules;

// A style sheet of a document, together with the element that contains it or refers to it
internal sealed class DocumentSheet
{
    public Element Owner { get; }

    public CssStyleSheet Sheet { get; }

    public DocumentSheet(Element owner, CssStyleSheet sheet)
    {
        Owner = owner;
        Sheet = sheet;
    }
}
