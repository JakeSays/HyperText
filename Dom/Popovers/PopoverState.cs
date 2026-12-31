using HyperText.Dom.Elements;

namespace HyperText.Dom.Popovers;

// What an element with the "popover" attribute remembers after it was opened for the first time.
internal sealed class PopoverState
{
    public bool IsOpen { get; set; }

    // The value of the attribute when the popover opened: "auto", "hint" or "manual". Null if it is
    // closed.
    public string? Mode { get; set; }

    // Whether the popover is opening or closing at the moment. A listener can call the methods
    // again.
    public bool IsChanging { get; set; }

    // The button that opened the popover. The popover counts as being inside of it.
    public Element? Invoker { get; set; }

    // Gets the focus back.
    public Element? PreviousFocus { get; set; }

    public ToggleReporter Reporter { get; }

    public PopoverState(HtmlElement element)
    {
        Reporter = new ToggleReporter(element);
    }
}
