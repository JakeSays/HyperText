using HyperText.Css.ObjectModel;
using HyperText.Dom;

namespace HyperText.Style.Rules;

// The text of a file that the application added for a "<link>" element or for "@import". A change
// stays in memory, because only the application can save the file.
internal sealed class ExternalSheetSource : SheetSource
{
    private readonly StyleEngine _engine;
    private readonly string _uri;
    private Element? _element;

    public override Element? Element => _element;

    public override bool IsElementContent => false;

    public ExternalSheetSource(StyleEngine engine, string uri)
    {
        _engine = engine;
        _uri = uri;
    }

    // The document can refer to the same file with another element later.
    public void ChangeElement(Element? element)
    {
        _element = element;
    }

    public override string? FindOtherText(string knownText)
    {
        return _engine.ExternalSheets.FindText(_uri) is { } text && text != knownText
            ? text
            : null;
    }

    public override void ChangeText(string text)
    {
        _engine.AddExternalSheet(_uri, text);
    }
}
