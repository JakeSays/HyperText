using HyperText.Dom.Events;

namespace HyperText.Dom;

// The old way to create events.
public sealed partial class Document
{
    /// <summary>
    /// Creates an event that still needs a type. <see cref="Event.Initialize" /> sets it. New code
    /// uses the constructors of the event classes instead.
    /// </summary>
    /// <param name="interfaceName">
    /// The name of a browser interface, such as <c>MouseEvent</c>, or an old one, such as
    /// <c>HTMLEvents</c>.
    /// The case does not matter.
    /// </param>
    /// <returns>The event.</returns>
    /// <exception cref="DomException">
    /// The interface is unknown, or it belongs to a feature that only browsers have.
    /// </exception>
    public Event CreateEvent(string interfaceName)
    {
        var created = AsciiLetters.ToLower(interfaceName) switch
        {
            "compositionevent" => new CompositionEvent(""),
            "customevent" => new CustomEvent(""),
            "dragevent" => new DragEvent(""),
            "event" or "events" or "htmlevents" or "svgevents" => new Event(""),
            "focusevent" => new FocusEvent(""),
            "keyboardevent" => new KeyboardEvent(""),
            "mouseevent" or "mouseevents" => new MouseEvent(""),
            "textevent" => new TextEvent(""),
            "touchevent" => new TouchEvent(""),
            "uievent" or "uievents" => new UiEvent(""),
            _ => throw new DomException(DomErrorKind.NotSupported, $"The interface '{interfaceName}' is not known."),
        };
        created.IsInitialized = false;
        return created;
    }
}
