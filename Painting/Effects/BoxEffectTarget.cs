using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Boxes;
using HyperText.Painting.Geometry;
using HyperText.Painting.Pages;
using HyperText.Style;

namespace HyperText.Painting.Effects;

// The box of an HTML element, or an inline element. Its lines have different areas, and the first one decides about most effects, as in Chrome.
internal sealed class BoxEffectTarget : EffectTarget
{
    // The border box, or the first line of an inline element
    private readonly BackgroundArea _area;
    private readonly PhysicalRect _rect;

    // The border box, or the rectangle around all lines of an inline element
    private readonly PhysicalRect _bounds;
    private readonly PhysicalStrut _borders;
    private readonly PhysicalStrut _padding;
    private readonly BoxFragment? _box;

    // The block with the lines of an inline element
    private readonly BoxFragment? _block;
    private readonly PhysicalOffset _blockOffset;

    public override ImmutableArray<EffectTarget> MaskTargets { get; }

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
                ? new PaintRect(0, 0, _bounds.Size.Width.ToSingle(), _bounds.Size.Height.ToSingle())
                : PageMeasurer.MeasureVisibleArea(_box);
            var scale = 1 / Style.EffectiveZoom;
            return new PaintRect(bounds.Left * scale, bounds.Top * scale, bounds.Right * scale, bounds.Bottom * scale);
        }
    }

    public override Vector2 FilterViewport => PaintRect.FromExactRect(_bounds).Size / Style.EffectiveZoom;

    public override Vector2 FilterOrigin => PaintRect.Snap(_bounds).TopLeft;

    public override float FilterScale => Style.EffectiveZoom;

    public override float FunctionScale => 1;

    public override BackgroundArea BorderArea => _area;

    public override bool AllowsReflection => _box is not null;

    // The box is null for an inline element.
    public BoxEffectTarget(Element element, ComputedStyle style, BackgroundArea area, BoxFragment? box)
        : base(element, style)
    {
        _area = area;
        _rect = area.PaintRect;
        _bounds = _rect;
        _borders = area.Borders;
        _padding = area.Padding;
        _box = box;
        MaskTargets = [this];
    }

    // An inline element with the areas of its lines, and the block with these lines
    public BoxEffectTarget(
        Element element,
        ComputedStyle style,
        ImmutableArray<BackgroundArea> areas,
        BoxFragment block,
        PhysicalOffset blockOffset)
        : this(element, style, areas[0], null)
    {
        _block = block;
        _blockOffset = blockOffset;
        if (areas.Length > 1)
        {
            MaskTargets = [.. areas.Select(area => new BoxEffectTarget(element, style, [area], block, blockOffset))];
            foreach (var area in areas)
            {
                _bounds = _bounds.Unite(area.PaintRect);
            }
        }
    }

    public override EffectTarget? FindBackdropTarget()
    {
        var area = _box is null
            ? new BackgroundArea(_bounds, _borders, _padding)
            : _area;
        return new BoxEffectTarget(Element, Style, area, null);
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
        var border = BorderShapes.GetExactBorder(Style, _rect);
        var shape = box is CssValueKeyword.MarginBox
            ? border.ExpandForShadow(widths * -1)
            : border.Expand(widths * -1);
        return shape.CreatePath();
    }

    public override PaintPath FindShapePath(CssValue shape, CssValueKeyword box)
    {
        return BasicShapes.Create(shape, PaintRect.FromExactRect(_rect.Shrink(FindDistances(box))), Style.EffectiveZoom);
    }

    // For the value "no-clip", the mask covers everything that the element can draw to.
    public override BackgroundArea FindMaskArea(BackgroundLayer layer)
    {
        if (layer.Clip is not CssValueKeyword.NoClip || (_box ?? _block) is not { } container)
        {
            return _area;
        }

        var offset = _box is null
            ? _blockOffset
            : _rect.Offset;
        var visibleArea = PageMeasurer.MeasureVisibleArea(container).Move(offset.Left.ToSingle(), offset.Top.ToSingle());
        return _area.WithPaintRect(visibleArea.Unite(PaintRect.FromExactRect(_rect)).RoundUp().ToPhysicalRect());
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
