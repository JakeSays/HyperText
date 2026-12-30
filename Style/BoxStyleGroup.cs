using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class BoxStyleGroup
{
    private StyleDisplay? _originalDisplay;

    // The display type before a rule such as "position: absolute" turned it into a block. The place of an absolute box depends
    // on it if the style does not define a place.
    public StyleDisplay OriginalDisplay
    {
        get => _originalDisplay ?? Display;
        set => _originalDisplay = value;
    }
}
