using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// Everything that a value can depend on: the fonts, the window, the colors of the host and the
// place of the element. The style engine provides this for each element.
internal abstract class CssValueContext
{
    // Whether "light-dark()" selects the second value.
    public abstract bool IsDark { get; }

    // The position of the element among its siblings. The first one has 1.
    public abstract int SiblingIndex { get; }

    public abstract int SiblingCount { get; }

    // The color that "currentcolor" stands for, or null if the word has to stay in the value.
    public virtual CssColor? TextColor => null;

    // How many pixels a unit of length has. That includes the property "zoom", so the size of a
    // pixel can differ from 1.
    public abstract double GetLengthSize(CssUnit unit);

    public abstract CssColor GetSystemColor(CssValueKeyword keyword);

    // A number from 0 up to 1, but never 1 itself. The same key always results in the same number.
    public abstract double GetRandomNumber(CssRandomKey key);

    // The place or the size of another element, or null if such an element does not exist. Only the
    // layout can find one.
    public virtual double? FindAnchorLength(CssMathAnchor anchor)
    {
        return null;
    }

    // Makes the whole value invalid, because an anchor is missing and the function does not contain
    // another length.
    public virtual void RejectAnchor()
    {
    }

    // The absolute URI, or null if the value is not a valid one.
    public abstract string? FindUri(CssUrlValue url);
}
