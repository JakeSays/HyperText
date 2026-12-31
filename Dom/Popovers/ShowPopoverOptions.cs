using HyperText.Dom.Elements;

namespace HyperText.Dom.Popovers;

/// <summary>How to open a popover.</summary>
public class ShowPopoverOptions
{
    /// <summary>
    /// The element that opens the popover, such as a button, or null. The popover stays open while
    /// the user works with the popover around this element.
    /// </summary>
    public HtmlElement? Source { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public ShowPopoverOptions()
    {
    }
}
