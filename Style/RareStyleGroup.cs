using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class RareStyleGroup
{
    // How the theme draws the element, after all other styles are known.
    public ControlAppearance ControlAppearance { get; set; }
}
