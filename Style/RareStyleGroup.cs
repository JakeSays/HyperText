using Std.Html.Style.Values;

namespace Std.Html.Style;

internal sealed partial class RareStyleGroup
{
    // How the theme draws the element, after all other styles are known.
    public ControlAppearance ControlAppearance { get; set; }
}
