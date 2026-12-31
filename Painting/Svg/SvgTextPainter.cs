// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Fonts.Glyphs;
using HyperText.Layout.Decorations;
using HyperText.Layout.Styles;
using HyperText.Layout.Svg;
using HyperText.Layout.Text;
using HyperText.Painting.Display;
using HyperText.Painting.Effects;
using HyperText.Painting.Text;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// Draws the text of SVG images. The letters can have the same colors and lines as shapes.
internal sealed class SvgTextPainter
{
    private readonly DisplayListBuilder _list;
    private readonly SvgPaintScene _scene;
    private readonly SvgFillFactory _fills;
    private readonly EffectPainter _effects;

    // The elements around the current letters that change their look, for example with an opacity
    private readonly List<SvgTextSpan> _openSpans = [];
    private readonly Stack<EffectScope> _openEffects = new();

    // The places of the ends of lines at the current text, or null if they are not known yet
    private DecorationSeries? _series;

    // The colors for the current letters if they are selected, or null
    private SelectionStyle? _selection;

    public SvgTextPainter(DisplayListBuilder list, SvgPaintScene scene, SvgFillFactory fills, EffectPainter effects)
    {
        _list = list;
        _scene = scene;
        _fills = fills;
        _effects = effects;
    }

    public void Draw(SvgText text, SvgPaintContext context)
    {
        _series = null;
        foreach (var fragment in text.Fragments)
        {
            OpenSpans(fragment.Span, context);
            if (!fragment.IsHidden && fragment.Span.IsVisible)
            {
                Draw(fragment, context);
            }
        }

        CloseSpans(0);
    }

    // Draws the letters of a fragment with the colors for selected text. The current coordinates
    // are those of their line.
    public void DrawSelected(SvgTextFragment fragment, SelectionStyle style)
    {
        if (Matrix3x2.Invert(fragment.FindLineTransform(out var origin), out var inverse))
        {
            _selection = style;
            DrawLetters(fragment, SvgPaintContext.Default, inverse, origin);
            _selection = null;
        }
    }

    // Ends the effects of the elements that do not contain the next letters, and starts those that
    // do.
    private void OpenSpans(SvgTextSpan span, SvgPaintContext context)
    {
        var spans = new List<SvgTextSpan>();
        for (var current = span; current.ParentSpan is not null; current = current.ParentSpan)
        {
            spans.Insert(0, current);
        }

        var count = 0;
        while (count < spans.Count && count < _openSpans.Count && spans[count] == _openSpans[count])
        {
            count++;
        }

        CloseSpans(count);
        for (var i = count; i < spans.Count; i++)
        {
            _openSpans.Add(spans[i]);
            _list.Save();
            _openEffects.Push(_effects.Begin(new SvgEffectTarget(spans[i]), context.HasOnlyShapes));
        }
    }

    private void CloseSpans(int count)
    {
        while (_openSpans.Count > count)
        {
            _effects.End(_openEffects.Pop());
            _list.Restore();
            _openSpans.RemoveAt(_openSpans.Count - 1);
        }
    }

    private void Draw(SvgTextFragment fragment, SvgPaintContext context)
    {
        // Vertical lines are drawn like horizontal ones, and then turned.
        var transform = fragment.FindLineTransform(out var origin);
        if (!Matrix3x2.Invert(transform, out var inverse))
        {
            return;
        }

        _list.Save();
        _list.Transform(transform);
        DrawLetters(fragment, context, inverse, origin);
        _list.Restore();
    }

    private void DrawLetters(SvgTextFragment fragment, SvgPaintContext context, Matrix3x2 inverse, Vector2 origin)
    {
        var glyphs = GlyphBlock.GetBlocks(fragment.Shape);
        var baseline = origin + new Vector2(0, fragment.Span.Metrics.Ascent.ToSingle());
        if (context.HasOnlyShapes)
        {
            foreach (var block in glyphs)
            {
                _list.Add(new GlyphStep(block, baseline, new SolidFill(PaintColor.Black)));
            }
        }
        else
        {
            if (fragment.Span.ScaledStyle.Text.Decorations.IsEmpty)
            {
                DrawGlyphs(fragment, context, inverse, glyphs, baseline);
                return;
            }

            var decorations = CreateDecorations(fragment, origin);
            var painter = CreateDecorationPainter(fragment, decorations, context, inverse, baseline);
            painter.DrawBehindText(decorations.Decorations, decorations.Boxes);
            DrawGlyphs(fragment, context, inverse, glyphs, baseline);
            painter.DrawThroughText(decorations.Decorations, decorations.Boxes);
        }
    }

    private SvgTextDecorations CreateDecorations(SvgTextFragment fragment, Vector2 origin)
    {
        var span = fragment.Span;
        var series = DecorationSeries.IsNecessary(span.ScaledStyle.Text.Decorations)
            ? _series ??= DecorationSeries.Create(span.Text)
            : null;
        return new SvgTextDecorations(fragment, origin, series, _scene.Fonts);
    }

    private void DrawGlyphs(SvgTextFragment fragment, SvgPaintContext context, Matrix3x2 inverse, ImmutableArray<GlyphBlock> glyphs, Vector2 baseline)
    {
        var paints = FindPaints(fragment.Span, fragment.Span, context, inverse);
        var shadows = _scene.Paper.IsPaper || _selection is not null
            ? []
            : Shadow.Create(fragment.Span.Style.Text.TextShadow, fragment.Span.Style);
        for (var i = 0; i < paints.Count; i++)
        {
            // Only the lowest part has a shadow.
            if (i == 0)
            {
                foreach (var shadow in shadows)
                {
                    foreach (var block in glyphs)
                    {
                        var place = baseline + UprightGlyphs.FindShadowOffset(block.Pose, shadow.Offset);
                        _list.Add(new GlyphStep(block, place, new SolidFill(shadow.PaintColor), 1, paints[i].Stroke, shadow.Deviation, true));
                    }
                }
            }

            foreach (var block in glyphs)
            {
                _list.Add(new GlyphStep(block, baseline, paints[i].Fill.Fill, paints[i].Fill.Opacity, paints[i].Stroke));
            }
        }
    }

    // The lines have the colors of the element that contains the property "text-decoration".
    private DecorationPainter CreateDecorationPainter(
        SvgTextFragment fragment,
        SvgTextDecorations decorations,
        SvgPaintContext context,
        Matrix3x2 inverse,
        Vector2 baseline)
    {
        var paints = FindPaints(fragment.Span.FindDecorationNode(), fragment.Span, context, inverse);
        return new DecorationPainter(_list, decorations.Placer, _scene.Fonts, [], fragment.Shape, baseline, decorations.Ascent, paints);
    }

    // The colors for the letters and for the lines around them, in the order of drawing. The node
    // can be another one than that of the text, but the order is always that of the text.
    private List<SvgTextPaint> FindPaints(SvgNode node, SvgTextSpan span, SvgPaintContext context, Matrix3x2 inverse)
    {
        var paints = new List<SvgTextPaint>();
        var shape = node.Style.Shape;
        foreach (var part in SvgPaints.FindOrder(span.Style))
        {
            switch (part)
            {
                case CssValueKeyword.Fill:
                    if (_fills.Create(node, _selection?.Fill ?? shape.Fill, shape.FillOpacity, context, inverse) is { } fill)
                    {
                        paints.Add(new SvgTextPaint(fill, null));
                    }

                    break;
                case CssValueKeyword.Stroke:
                    // The line belongs to the image, so it grows with it.
                    var scale = node.Style.Geometry.VectorEffect is CssValueKeyword.NonScalingStroke
                        ? 1
                        : span.Scale;
                    var stroke = SvgStrokes.Create(node, scale);
                    if (stroke.Width > 0
                        && _fills.Create(node, _selection?.Stroke ?? shape.Stroke, shape.StrokeOpacity, context, inverse) is { } strokeFill)
                    {
                        paints.Add(new SvgTextPaint(strokeFill, stroke));
                    }

                    break;
                case CssValueKeyword.Markers:
                    // A text does not have symbols at its corners.
                    break;
                default:
                    throw new InvalidOperationException($"The part '{part}' of a text is not defined.");
            }
        }

        return paints;
    }
}
