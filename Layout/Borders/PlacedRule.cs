using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Borders;

// A straight line on the page: a border that two cells share, or a rule between columns or rows
internal readonly struct PlacedRule
{
    // The place in whole pixels
    public PaintRect Rect { get; }

    // The side of a box on which a border would look like this line
    public BoxSide Side { get; }

    public CssValueKeyword LineStyle { get; }

    public CssColor Color { get; }

    public PlacedRule(PaintRect rect, BoxSide side, CssValueKeyword lineStyle, CssColor color)
    {
        Rect = rect;
        Side = side;
        LineStyle = lineStyle;
        Color = color;
    }
}
