using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Style.Anchors;

namespace HyperText.Style.Tests.Anchors;

// Stands for the layout. All anchors have the same length, or none of them exists.
internal sealed class FixedAnchors : AnchorSource
{
    private readonly float? _length;

    public override CssWritingDirection ContainerDirection => new(CssValueKeyword.HorizontalTb, false);

    public FixedAnchors(float? length)
    {
        _length = length;
    }

    public override float? FindLength(AnchorQuery query, StyleBuilder builder)
    {
        return _length;
    }
}
