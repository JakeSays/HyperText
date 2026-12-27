using System;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Pages;
using Std.Html.Style;

namespace Std.Html.Painting.Effects;

// The box of an HTML element, or the part of an inline element in one line
internal sealed class BoxEffectTarget : EffectTarget
{
    private readonly PhysicalRect _rect;
    private readonly PhysicalStrut _borders;
    private readonly PhysicalStrut _padding;
    private readonly BoxFragment? _box;

    public override Matrix3x2 UserSpace => Matrix3x2.CreateScale(Style.EffectiveZoom) * Matrix3x2.CreateTranslation(PaintRect.FromExactRect(_rect).TopLeft);

    public override Matrix3x2 MaskTransform => Matrix3x2.Identity;

    public override PaintRect ReferenceBox
    {
        get
        {
            var size = PaintRect.FromExactRect(_rect).Size / Style.EffectiveZoom;
            return new PaintRect(0, 0, size.X, size.Y);
        }
    }

    public override PaintRect FilterBox
    {
        get
        {
            var bounds = _box is null
                ? new PaintRect(0, 0, _rect.Size.Width.ToSingle(), _rect.Size.Height.ToSingle())
                : PageMeasurer.MeasureVisibleArea(_box);
            var scale = 1 / Style.EffectiveZoom;
            return new PaintRect(bounds.Left * scale, bounds.Top * scale, bounds.Right * scale, bounds.Bottom * scale);
        }
    }

    public override Vector2 FilterViewport => ReferenceBox.Size;

    public override Vector2 FilterOrigin => PaintRect.Snap(_rect).TopLeft;

    public override float FilterScale => Style.EffectiveZoom;

    public override float FunctionScale => 1;

    // The rectangle is that of the border. The box is null for an inline element.
    public BoxEffectTarget(Element element, ComputedStyle style, PhysicalRect rect, PhysicalStrut borders, PhysicalStrut padding, BoxFragment? box)
        : base(element, style)
    {
        _rect = rect;
        _borders = borders;
        _padding = padding;
        _box = box;
    }

    // The corners of the box can be round.
    public override PaintPath FindBoxPath(CssValueKeyword box)
    {
        var distances = FindDistances(box);
        var widths = new EdgeWidths(
            distances.Top.ToSingle(),
            distances.Right.ToSingle(),
            distances.Bottom.ToSingle(),
            distances.Left.ToSingle());
        return PaintPath.CreateRounded(BorderShapes.GetExactBorder(Style, _rect).Expand(widths * -1));
    }

    public override PaintPath FindShapePath(CssValue shape, CssValueKeyword box)
    {
        return BasicShapes.Create(shape, PaintRect.FromExactRect(_rect.Shrink(FindDistances(box))), Style.EffectiveZoom);
    }

    public override BackgroundArea FindMaskArea(BackgroundLayer layer)
    {
        return new BackgroundArea(_rect, _borders, _padding);
    }

    // How far the edges of the box are from the outside of the border. The numbers are negative for the margin.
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
        var edge = Style.Edge;
        return new PhysicalStrut(
            -edge.MarginTop.ToLayoutUnit(LayoutUnit.Zero),
            -edge.MarginRight.ToLayoutUnit(LayoutUnit.Zero),
            -edge.MarginBottom.ToLayoutUnit(LayoutUnit.Zero),
            -edge.MarginLeft.ToLayoutUnit(LayoutUnit.Zero));
    }
}
