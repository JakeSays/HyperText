// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Display;
using Std.Html.Painting.Effects;

namespace Std.Html.Painting.Svg;

// Draws the text of SVG images. The letters can have the same colors and lines as shapes.
internal sealed class SvgTextPainter
{
    private const float QuarterTurn = MathF.PI / 2;

    private readonly DisplayListBuilder _list;
    private readonly SvgScene _scene;
    private readonly SvgFillFactory _fills;
    private readonly EffectPainter _effects;

    // The elements around the current letters that change their look, for example with an opacity
    private readonly List<SvgTextSpan> _openSpans = [];
    private readonly Stack<EffectScope> _openEffects = new();

    public SvgTextPainter(DisplayListBuilder list, SvgScene scene, SvgFillFactory fills, EffectPainter effects)
    {
        _list = list;
        _scene = scene;
        _fills = fills;
        _effects = effects;
    }

    public void Draw(SvgText text, SvgPaintContext context)
    {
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

    // Ends the effects of the elements that do not contain the next letters, and starts those that do.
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
        // From the place of the letters to the coordinates of the image
        var rect = fragment.Rect;
        var transform = fragment.FindPaintTransform() * Matrix3x2.CreateScale(1 / fragment.Span.Scale);
        var style = fragment.Span.ScaledStyle;
        var origin = rect.TopLeft;
        var width = rect.Width / fragment.LengthScale;
        if (!fragment.IsHorizontal)
        {
            // Vertical lines are drawn like horizontal ones, and then turned.
            var isUpward = style.Text.WritingMode is CssValueKeyword.SidewaysLr;
            var rotation = isUpward
                ? Matrix3x2.CreateRotation(-QuarterTurn) * Matrix3x2.CreateTranslation(rect.BottomLeft)
                : Matrix3x2.CreateRotation(QuarterTurn) * Matrix3x2.CreateTranslation(rect.TopRight);
            transform = rotation * transform;
            origin = Vector2.Zero;
            width = rect.Height / fragment.LengthScale;
        }

        if (!Matrix3x2.Invert(transform, out var inverse))
        {
            return;
        }

        _list.Save();
        _list.Transform(transform);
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
            var decorations = CreateDecorations(fragment, context, inverse, origin, width, glyphs, baseline);
            decorations?.DrawBehindText();
            DrawGlyphs(fragment, context, inverse, glyphs, baseline);
            decorations?.DrawThroughText();
        }

        _list.Restore();
    }

    private void DrawGlyphs(SvgTextFragment fragment, SvgPaintContext context, Matrix3x2 inverse, ImmutableArray<GlyphBlock> glyphs, Vector2 baseline)
    {
        var paints = FindPaints(fragment.Span, fragment.Span, context, inverse);
        var shadows = Shadow.Create(fragment.Span.Style.Text.TextShadow, fragment.Span.Style);
        for (var i = 0; i < paints.Count; i++)
        {
            // Only the lowest part has a shadow.
            if (i == 0)
            {
                foreach (var shadow in shadows)
                {
                    foreach (var block in glyphs)
                    {
                        _list.Add(new GlyphStep(block, baseline + shadow.Offset, new SolidFill(shadow.Color), 1, paints[i].Stroke, shadow.Deviation));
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
    private SvgDecorationPainter? CreateDecorations(
        SvgTextFragment fragment,
        SvgPaintContext context,
        Matrix3x2 inverse,
        Vector2 origin,
        float width,
        ImmutableArray<GlyphBlock> glyphs,
        Vector2 baseline)
    {
        var span = fragment.Span;
        if (span.ScaledStyle.Text.Decorations.IsEmpty)
        {
            return null;
        }

        var paints = FindPaints(span.FindDecorationNode(), span, context, inverse);
        return new SvgDecorationPainter(_list, span.ScaledStyle, _scene.Fonts, paints, origin, width, glyphs, baseline);
    }

    // The colors for the letters and for the lines around them, in the order of drawing. The node can be another one than that of
    // the text, but the order is always that of the text.
    private List<SvgTextPaint> FindPaints(SvgNode node, SvgTextSpan span, SvgPaintContext context, Matrix3x2 inverse)
    {
        var paints = new List<SvgTextPaint>();
        var shape = node.Style.Shape;
        foreach (var part in SvgPaints.FindOrder(span.Style))
        {
            switch (part)
            {
                case CssValueKeyword.Fill:
                    if (_fills.Create(node, shape.Fill, shape.FillOpacity, context, inverse) is { } fill)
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
                    if (stroke.Width > 0 && _fills.Create(node, shape.Stroke, shape.StrokeOpacity, context, inverse) is { } strokeFill)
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
