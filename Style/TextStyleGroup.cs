using System.Collections.Immutable;
using Std.Html.Style.Values;

namespace Std.Html.Style;

internal sealed partial class TextStyleGroup
{
    // The lines at the text, from the outermost element that has some to the element itself.
    public ImmutableArray<TextDecoration> Decorations { get; set; } = [];
}
