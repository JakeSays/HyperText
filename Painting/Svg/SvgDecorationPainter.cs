using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Display;
using Std.Html.Painting.Fonts;
using Std.Html.Painting.Text;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Svg;

// Draws the lines below, above and through the letters of an SVG text. They can have gradients and outlines like the letters.
internal sealed class SvgDecorationPainter
{
    private readonly DecorationPainter _painter;
    private readonly ImmutableArray<TextDecoration> _decorations;
    private readonly DecoratingBox[] _boxes;

    // The origin is the upper left corner of the text, and the baseline is the start of the letters.
    public SvgDecorationPainter(
        DisplayListBuilder list,
        ComputedStyle style,
        SkiaFontProvider fonts,
        List<SvgTextPaint> paints,
        Vector2 origin,
        float width,
        ImmutableArray<GlyphBlock> glyphs,
        Vector2 baseline)
    {
        _decorations = style.Text.Decorations;
        var offset = new PhysicalOffset(LayoutUnit.FromPixels(origin.X), LayoutUnit.FromPixels(origin.Y));
        _boxes = new DecoratingBox[_decorations.Length];
        Array.Fill(_boxes, new DecoratingBox(offset, style, fonts));
        _painter = new DecorationPainter(list, style, offset, width, default, [], glyphs, baseline, _boxes[0].Font.Ascent, paints);
    }

    public void DrawBehindText()
    {
        _painter.DrawBehindText(_decorations, _boxes);
    }

    public void DrawThroughText()
    {
        _painter.DrawThroughText(_decorations, _boxes);
    }
}
