using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Borders;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Shapes;

// The shapes for the box of an HTML element, or for the first line of an inline element
internal sealed class BoxClipPathFinder : ClipPathFinder
{
    private readonly ComputedStyle _style;

    // The border box
    private readonly PhysicalRect _rect;
    private readonly PhysicalStrut _borders;
    private readonly PhysicalStrut _padding;

    public BoxClipPathFinder(ComputedStyle style, BackgroundArea area)
    {
        _style = style;
        _rect = area.PaintRect;
        _borders = area.Borders;
        _padding = area.Padding;
    }

    // The corners of the box can be round.
    protected override PaintPath FindBoxPath(CssValueKeyword box)
    {
        var distances = FindDistances(box);
        var widths = new EdgeWidths(
            distances.Top.ToSingle(),
            distances.Right.ToSingle(),
            distances.Bottom.ToSingle(),
            distances.Left.ToSingle());
        var border = BorderShapes.GetExactBorder(_style, _rect);
        var shape = box is CssValueKeyword.MarginBox
            ? border.ExpandForShadow(widths * -1)
            : border.Expand(widths * -1);
        return CornerOutlines.CreatePath(shape);
    }

    protected override PaintPath FindShapePath(CssValue shape, CssValueKeyword box)
    {
        return BasicShapes.Create(shape, PaintRect.FromExactRect(_rect.Shrink(FindDistances(box))), _style.EffectiveZoom);
    }

    // How far the edges of the box are from the outside of the border. The numbers are negative for
    // the margin.
    private PhysicalStrut FindDistances(CssValueKeyword box)
    {
        return box switch
        {
            CssValueKeyword.PaddingBox => _borders,
            CssValueKeyword.ContentBox or CssValueKeyword.FillBox => _borders + _padding,
            CssValueKeyword.BorderBox or CssValueKeyword.StrokeBox or CssValueKeyword.ViewBox => default,
            CssValueKeyword.MarginBox => FindMargins(),
            _ => throw new ArgumentOutOfRangeException(nameof(box), box, "The box is not defined."),
        };
    }

    // The width of the container is not known here, so percentages do not count.
    private PhysicalStrut FindMargins()
    {
        var edge = _style.Edge;
        return new PhysicalStrut(
            -edge.MarginTop.ToLayoutUnit(LayoutUnit.Zero),
            -edge.MarginRight.ToLayoutUnit(LayoutUnit.Zero),
            -edge.MarginBottom.ToLayoutUnit(LayoutUnit.Zero),
            -edge.MarginLeft.ToLayoutUnit(LayoutUnit.Zero));
    }
}
