using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Gaps;

// A line in a gap between two columns or rows
internal readonly struct GapRule
{
    // The place in the box
    public PhysicalRect Rect { get; }

    // The side of a box on which a border would look like this line
    public BoxSide Side { get; }

    public CssValueKeyword LineStyle { get; }

    public CssColor Color { get; }

    public GapRule(PhysicalRect rect, BoxSide side, CssValueKeyword lineStyle, CssColor color)
    {
        Rect = rect;
        Side = side;
        LineStyle = lineStyle;
        Color = color;
    }
}
