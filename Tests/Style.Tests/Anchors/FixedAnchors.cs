using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Style.Anchors;

namespace Std.Html.Style.Tests.Anchors;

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
