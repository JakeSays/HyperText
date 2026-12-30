using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class TextStyleGroup
{
    // The lines at the text, from the outermost element that has some to the element itself.
    public ImmutableArray<TextDecoration> Decorations { get; set; } = [];

    // Whether the lines are vertical, and even Latin letters are below each other.
    public bool HasUprightLetters => WritingMode is CssValueKeyword.VerticalRl or CssValueKeyword.VerticalLr
        && TextOrientation is CssValueKeyword.Upright;
}
