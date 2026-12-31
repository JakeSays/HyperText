using HyperText.Dom;

namespace HyperText.Css.ObjectModel;

// The text in a "<style>" element
internal sealed class ElementSheetSource : SheetSource
{
    // The state of the document when the text was compared the last time. The text can only be a
    // different one after a change of the document.
    private Document _document;
    private long _changeCount;

    public override Element Element { get; }

    public override bool IsElementContent => true;

    public ElementSheetSource(Element element)
    {
        Element = element;
        _document = element.Document;
        _changeCount = _document.ChangeCount;
    }

    public override string? FindOtherText(string knownText)
    {
        var document = Element.Document;
        if (document == _document && document.ChangeCount == _changeCount)
        {
            return null;
        }

        _document = document;
        _changeCount = document.ChangeCount;
        var text = Element.GetChildText();
        return text == knownText
            ? null
            : text;
    }

    public override void ChangeText(string text)
    {
        // The same text node stays, so that selections and observers of the application keep their
        // connection with it.
        if (Element.FirstChild is Text node && node == Element.LastChild)
        {
            node.Data = text;
        }
        else
        {
            Element.TextContent = text;
        }
    }
}
