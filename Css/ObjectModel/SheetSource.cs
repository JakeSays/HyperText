using HyperText.Dom;

namespace HyperText.Css.ObjectModel;

// Where the text of a style sheet comes from. A change of the style sheet also changes the text
// there, and the other way around.
internal abstract class SheetSource
{
    // The element that contains the style sheet or refers to it, or null if another style sheet
    // imports it
    public abstract Element? Element { get; }

    // Whether the text is in an element, where an end tag would end it.
    public abstract bool IsElementContent { get; }

    // The current text if it is a different one, or null if nothing changed.
    public abstract string? FindOtherText(string knownText);

    public abstract void ChangeText(string text);
}
