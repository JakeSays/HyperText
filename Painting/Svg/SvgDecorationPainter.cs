using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Painting.Fonts;
using HyperText.Painting.Text;
using HyperText.Style.Values;

namespace HyperText.Painting.Svg;

// Draws the lines below, above and through the letters of an SVG text. They can have gradients and outlines like the letters.
internal sealed class SvgDecorationPainter
{
    private readonly DecorationPainter _painter;
    private readonly ImmutableArray<TextDecoration> _decorations;
    private readonly DecoratingBox[] _boxes;

    // The origin is the upper left corner of the text, and the baseline is the start of the letters. The series is null if it does not have an effect.
    public SvgDecorationPainter(
        DisplayListBuilder list,
        DecorationSeries? series,
        SvgTextFragment fragment,
        SkiaFontProvider fonts,
        List<SvgTextPaint> paints,
        Vector2 origin,
        float width,
        ImmutableArray<GlyphBlock> glyphs,
        Vector2 baseline)
    {
        var style = fragment.Span.ScaledStyle;
        _decorations = style.Text.Decorations;
        var offset = new PhysicalOffset(LayoutUnit.FromPixels(origin.X), LayoutUnit.FromPixels(origin.Y));
        _boxes = new DecoratingBox[_decorations.Length];
        Array.Fill(_boxes, new DecoratingBox(offset, style, fonts));
        for (var i = 0; series is not null && i < _boxes.Length; i++)
        {
            _boxes[i] = new DecoratingBox(_boxes[i], series.FindPart(fragment.VisualIndex, i));
        }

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
