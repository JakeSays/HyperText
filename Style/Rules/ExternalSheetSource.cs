using HyperText.Css.ObjectModel;
using HyperText.Dom;

namespace HyperText.Style.Rules;

// The text of a file that the application added for a "<link>" element or for "@import". A change stays in memory, because only the application can save the file.
internal sealed class ExternalSheetSource : SheetSource
{
    private readonly StyleEngine _engine;
    private readonly string _address;
    private Element? _element;

    public override Element? Element => _element;

    public override bool IsElementContent => false;

    public ExternalSheetSource(StyleEngine engine, string address)
    {
        _engine = engine;
        _address = address;
    }

    // The document can refer to the same file with another element later.
    public void ChangeElement(Element? element)
    {
        _element = element;
    }

    public override string? FindOtherText(string knownText)
    {
        return _engine.ExternalSheets.FindText(_address) is { } text && text != knownText
            ? text
            : null;
    }

    public override void ChangeText(string text)
    {
        _engine.AddExternalSheet(_address, text);
    }
}
