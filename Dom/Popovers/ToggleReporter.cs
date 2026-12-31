using HyperText.Dom.Elements;
using HyperText.Dom.Events;

namespace HyperText.Dom.Popovers;

// Sends the event "toggle" after an element opened or closed. Several changes in a row cause one
// event.
internal sealed class ToggleReporter
{
    private const string OpenState = "open";
    private const string ClosedState = "closed";

    private readonly HtmlElement _element;
    private bool _isQueued;
    private bool _wasOpen;
    private bool _isOpen;
    private Element? _source;

    public ToggleReporter(HtmlElement element)
    {
        _element = element;
    }

    public static ToggleEvent CreateEvent(string type, bool wasOpen, bool isOpen, bool isCancelable, Element? source)
    {
        var options = new ToggleEventOptions
        {
            IsCancelable = isCancelable,
            OldState = GetText(wasOpen),
            NewState = GetText(isOpen),
            Source = source,
        };
        return new ToggleEvent(type, options);
    }

    public void Queue(bool isOpen, Element? source)
    {
        _isOpen = isOpen;
        _source = source;
        if (!_isQueued)
        {
            _isQueued = true;
            _wasOpen = !isOpen;
            _element.Document.Microtasks.Enqueue(Report);
        }
    }

    private static string GetText(bool isOpen)
    {
        return isOpen
            ? OpenState
            : ClosedState;
    }

    private void Report()
    {
        _isQueued = false;
        var source = _source;
        _source = null;
        _element.DispatchTrustedEvent(CreateEvent("toggle", _wasOpen, _isOpen, false, source));
    }
}
