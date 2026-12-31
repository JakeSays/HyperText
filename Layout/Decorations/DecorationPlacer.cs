// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Decorations;

// Finds the places of the lines below, above and through a text. The coordinates are those of the
// line of text, from its start at the top left.
internal sealed class DecorationPlacer
{
    private readonly ComputedStyle _style;
    private readonly PhysicalOffset _origin;
    private readonly float _width;

    // The distance of the block from the start of the page
    private readonly PhysicalOffset _blockOffset;
    private readonly float _minimumThickness;

    // An SVG image can be larger on the screen, so thinner lines are possible there.
    public DecorationPlacer(ComputedStyle style, PhysicalOffset origin, float width, PhysicalOffset blockOffset, bool isInDrawing)
    {
        _style = style;
        _origin = origin;
        _width = width;
        _blockOffset = blockOffset;
        _minimumThickness = isInDrawing
            ? 0
            : 1;
    }

    // Finds the area of the lines below and above a text, from the top of the text. The width does
    // not have a meaning.
    public static PaintRect? MeasureLines(ImmutableArray<TextDecoration> decorations, DecoratingBox box)
    {
        PaintRect? bounds = null;
        foreach (var decoration in decorations)
        {
            var thickness = FindThickness(decoration, box, 1);
            if (HasLowerLine(decoration, box))
            {
                var line = CreateLowerLine(decoration, thickness, 0);
                AddBounds(ref bounds, line, FindLowerOffset(decoration, box, thickness), thickness);
            }

            if (HasUpperLine(decoration, box))
            {
                var line = CreateUpperLine(decoration, thickness, 0);
                AddBounds(ref bounds, line, FindUpperOffset(decoration, box, thickness), thickness);
            }
        }

        return bounds;
    }

    // The lines that are behind the letters. Each decoration has the box of the element that it
    // comes from.
    public List<PlacedDecoration> FindLinesBehindText(ImmutableArray<TextDecoration> decorations, ReadOnlySpan<DecoratingBox> boxes)
    {
        var lines = new List<PlacedDecoration>();
        for (var i = 0; i < decorations.Length; i++)
        {
            var decoration = decorations[i];
            var box = boxes[i];
            var thickness = FindThickness(decoration, box, _minimumThickness);
            var insets = FindInsets(decoration, box, thickness);
            var waveShift = FindWaveShift(box) + insets.Left;
            if (HasLowerLine(decoration, box))
            {
                var distance = _blockOffset.Top + box.Offset.Top - _origin.Top;
                var top = FindLowerOffset(decoration, box, thickness) + distance.ToSingle();
                Add(lines, FindLowerKind(box), CreateLowerLine(decoration, thickness, waveShift), decoration, top, thickness, insets);
            }

            if (HasUpperLine(decoration, box))
            {
                var line = CreateUpperLine(decoration, thickness, waveShift);
                Add(lines, FindUpperKind(box), line, decoration, FindUpperOffset(decoration, box, thickness), thickness, insets);
            }
        }

        return lines;
    }

    // The lines that go through the letters
    public List<PlacedDecoration> FindLinesThroughText(ImmutableArray<TextDecoration> decorations, ReadOnlySpan<DecoratingBox> boxes)
    {
        var lines = new List<PlacedDecoration>();
        for (var i = 0; i < decorations.Length; i++)
        {
            var decoration = decorations[i];
            if (!decoration.Lines.HasFlag(StyleTextLines.LineThrough))
            {
                continue;
            }

            // A thicker line grows in both directions.
            var thickness = FindThickness(decoration, boxes[i], _minimumThickness);
            var insets = FindInsets(decoration, boxes[i], thickness);
            var top = (2 * boxes[i].Font.Ascent / 3) - (thickness / 2);
            var line = new DecorationLine(decoration.LineStyle, MathF.Floor(thickness + 1), 0, FindWaveShift(boxes[i]) + insets.Left);
            Add(lines, StyleTextLines.LineThrough, line, decoration, top, thickness, insets);
        }

        return lines;
    }

    // The boxes for the lines at a text. If the elements of the lines are not known, the lines
    // relate to the text itself. This is also the case in vertical lines.
    public static DecoratingBox[] FindBoxes(
        ComputedStyle style,
        ReadOnlySpan<DecoratingBox> boxes,
        TextPosition position,
        PhysicalOffset blockOffset,
        FontProvider fonts)
    {
        var decorations = style.Text.Decorations;
        if (!position.IsVertical && boxes.Length == decorations.Length)
        {
            return boxes.ToArray();
        }

        var ownBoxes = new DecoratingBox[decorations.Length];
        Array.Fill(ownBoxes, new DecoratingBox(position.Offset - blockOffset, style, fonts));
        for (var i = 0; i < boxes.Length && i < ownBoxes.Length; i++)
        {
            ownBoxes[i] = new DecoratingBox(ownBoxes[i], boxes[i].Part);
        }

        return ownBoxes;
    }

    // The gaps in a line where letters such as "g" would cross it. The start of the letters is on
    // their baseline, and the ascent is that of the text.
    public List<PaintRect> FindGaps(PlacedDecoration line, ShapedText letters, Vector2 textStart, float ascent, FontProvider fonts)
    {
        // The largest distance between a letter and the gap in the line
        const float MaximumDistance = 13;
        const float IgnoredHeight = 0.5f;
        var gaps = new List<PaintRect>();
        if (_style.Text.TextDecorationSkipInk is CssValueKeyword.None)
        {
            return gaps;
        }

        var bounds = line.Bounds;
        var baseline = _origin.Top.ToSingle() + ascent;
        var top = bounds.Top + IgnoredHeight - baseline;
        var bottom = bounds.Bottom - IgnoredHeight - baseline;
        if (bottom < top)
        {
            return gaps;
        }

        var distance = MathF.Min(line.Thickness, MaximumDistance);
        var includesIdeographs = _style.Text.TextDecorationSkipInk is CssValueKeyword.All;
        foreach (var place in fonts.FindIntersections(letters, top, bottom, includesIdeographs))
        {
            gaps.Add(new PaintRect(
                textStart.X + place.X - distance,
                textStart.Y + top - 1,
                textStart.X + place.Y + distance,
                textStart.Y + bottom + 1));
        }

        return gaps;
    }

    private static void AddBounds(ref PaintRect? bounds, DecorationLine line, float top, float thickness)
    {
        var rect = line.FindBounds(PaintRect.FromSize(0, top, 1, thickness));
        bounds = bounds?.Unite(rect) ?? rect;
    }

    // In some vertical lines, the line that is usually below the text is on its other side.
    private static StyleTextLines FindLowerKind(DecoratingBox box)
    {
        return box.UnderlinePosition is UnderlinePosition.Over
            ? StyleTextLines.Overline
            : StyleTextLines.Underline;
    }

    private static StyleTextLines FindUpperKind(DecoratingBox box)
    {
        return box.UnderlinePosition is UnderlinePosition.Over
            ? StyleTextLines.Underline
            : StyleTextLines.Overline;
    }

    private static bool HasLowerLine(TextDecoration decoration, DecoratingBox box)
    {
        return decoration.Lines.HasFlag(FindLowerKind(box));
    }

    private static bool HasUpperLine(TextDecoration decoration, DecoratingBox box)
    {
        return decoration.Lines.HasFlag(FindUpperKind(box));
    }

    private static DecorationLine CreateLowerLine(TextDecoration decoration, float thickness, float waveShift)
    {
        return new DecorationLine(decoration.LineStyle, thickness + 1, thickness + 1, waveShift);
    }

    private static DecorationLine CreateUpperLine(TextDecoration decoration, float thickness, float waveShift)
    {
        return new DecorationLine(decoration.LineStyle, -thickness - 1, -thickness - 1, waveShift);
    }

    // The part of the inset that remains for the current text. Only the first text can have a
    // longer line.
    private static float LimitInset(float inset, float previousWidth)
    {
        if (inset > 0)
        {
            return float.Max(inset - previousWidth, 0);
        }

        return previousWidth == 0
            ? inset
            : 0;
    }

    private static float FindThickness(TextDecoration decoration, DecoratingBox box, float minimum)
    {
        const float UsualPart = 10;
        var usualThickness = box.FontSize / UsualPart;
        var thickness = decoration.Thickness switch
        {
            { IsAuto: true } => usualThickness,
            { IsKeyword: true } => box.Font.UnderlineThickness ?? usualThickness,
            _ => MathF.Round(decoration.Thickness.ToSingle(box.FontSize), MidpointRounding.AwayFromZero),
        };
        return MathF.Max(minimum, thickness);
    }

    // The distance of the line below the text from the top of the text
    private static float FindLowerOffset(TextDecoration decoration, DecoratingBox box, float thickness)
    {
        var offset = decoration.UnderlineOffset.IsAuto
            ? 0
            : decoration.UnderlineOffset.ToSingle(box.FontSize);
        switch (box.UnderlinePosition)
        {
            case UnderlinePosition.Under:
                return (FindEmBottom(box) + LayoutUnit.Round(offset)).ToFloor() + 1;
            case UnderlinePosition.Over:
                // This is the line that is usually above the text. It does not have a distance of
                // its own.
                return FindEmBottom(box).ToFloor() + 1;
            case UnderlinePosition.Font when box.Font.UnderlinePosition is { } position && position != 0:
                return MathF.Round(box.Font.Ascent + position + offset, MidpointRounding.AwayFromZero);
            case UnderlinePosition.Font:
            case UnderlinePosition.Baseline:
                // A line at the usual place needs a gap below the letters.
                var gap = decoration.UnderlineOffset.IsAuto
                    ? Math.Max(1, (int)MathF.Ceiling(thickness / 2))
                    : 0;
                return box.Font.Metrics.Ascent.ToInteger() + gap + (int)MathF.Round(offset, MidpointRounding.AwayFromZero);
            default:
                throw new ArgumentOutOfRangeException(nameof(box), box.UnderlinePosition, "The position of the line is not defined.");
        }
    }

    // The distance of the line above the text from the top of the text. It is negative.
    private static float FindUpperOffset(TextDecoration decoration, DecoratingBox box, float thickness)
    {
        var lineTop = -MathF.Floor(thickness);
        if (box.UnderlinePosition is not UnderlinePosition.Over)
        {
            // Chrome rounds the middle of a vertical line here.
            var isOddHeight = int.IsOddInteger(box.Font.Metrics.Ascent.ToInteger() + box.Font.Metrics.Descent.ToInteger());
            return box.HasCentralBaseline && isOddHeight
                ? lineTop - 1
                : lineTop;
        }

        var offset = decoration.UnderlineOffset.IsAuto
            ? 0
            : decoration.UnderlineOffset.ToSingle(box.FontSize);
        var emBottom = FindEmBottom(box);
        var emTop = emBottom - LayoutUnit.Round(box.Font.Size);
        return (emTop - LayoutUnit.Round(offset)).ToFloor() - 1 + lineTop;
    }

    // The lower edge of a box with the size of the font, from the top of the text
    private static LayoutUnit FindEmBottom(DecoratingBox box)
    {
        var metrics = box.Font.Metrics;
        return box.HasCentralBaseline
            ? LayoutUnit.Round((metrics.Ascent + metrics.Descent).ToSingle() / 2) + (LayoutUnit.Round(box.Font.Size) / 2)
            : metrics.Ascent + metrics.GetSquareMetrics(false).Descent;
    }

    // A line that is shorter than its insets is not visible.
    private void Add(
        List<PlacedDecoration> lines,
        StyleTextLines kind,
        DecorationLine line,
        TextDecoration decoration,
        float top,
        float thickness,
        EdgeWidths insets)
    {
        var rect = PaintRect.FromSize(
            _origin.Left.ToSingle() + insets.Left,
            _origin.Top.ToSingle() + top,
            _width - insets.Left - insets.Right,
            thickness);
        if (rect.Width > 0)
        {
            lines.Add(new PlacedDecoration(decoration, kind, line, rect, thickness));
        }
    }

    // How much shorter the line is than the current text, from the property
    // "text-decoration-inset". Only the left and the right side matter.
    private EdgeWidths FindInsets(TextDecoration decoration, DecoratingBox box, float thickness)
    {
        float start;
        float end;
        if (decoration.StartInset.IsAuto)
        {
            // Each text has ends of its own.
            start = TextDecoration.FindAutomaticInset(thickness);
            end = start;
        }
        else if (decoration.HasInsetInSeries)
        {
            var totalWidth = decoration.IsCloned
                ? _width
                : box.Part.Before + _width + box.Part.After;
            start = LimitInset(decoration.StartInset.ToSingle(totalWidth), box.Part.Before);
            end = LimitInset(decoration.EndInset.ToSingle(totalWidth), box.Part.After);
        }
        else
        {
            return default;
        }

        return _style.Text.Direction is CssValueKeyword.Rtl
            ? new EdgeWidths(0, start, 0, end)
            : new EdgeWidths(0, end, 0, start);
    }

    // A wave continues where the previous text of the same element ends.
    private float FindWaveShift(DecoratingBox box)
    {
        return (_origin.Left - _blockOffset.Left - box.Offset.Left).ToSingle();
    }
}
