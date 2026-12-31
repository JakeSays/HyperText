// Copyright 2005 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Svg;

// The properties "dominant-baseline", "alignment-baseline" and "baseline-shift", which move the
// letters up or down.
internal static class SvgBaselines
{
    // How far the highest letters are above the line. Chromium estimates the lines that most fonts
    // do not define.
    public static LayoutUnit GetAscent(FontMetrics font, SvgBaseline baseline)
    {
        const float MathematicalPart = 0.5f;
        const float HangingPart = 0.2f;
        var ascent = font.Ascent.ToSingle();
        var height = ascent + font.Descent.ToSingle();
        return LayoutUnit.Round(baseline switch
        {
            SvgBaseline.Alphabetic => ascent,
            SvgBaseline.Central => height / 2,
            SvgBaseline.TextBottom => height,
            SvgBaseline.Ideographic => height,
            SvgBaseline.XMiddle => ascent - (font.XHeight / 2),
            SvgBaseline.Mathematical => ascent * MathematicalPart,
            SvgBaseline.Hanging => ascent * HangingPart,
            SvgBaseline.TextTop => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(baseline), baseline, "The line is not defined."),
        });
    }

    public static LayoutUnit GetDescent(FontMetrics font, SvgBaseline baseline)
    {
        return font.Ascent + font.Descent - GetAscent(font, baseline);
    }

    // The line of the element itself, or null for the word "auto"
    public static SvgBaseline? FindDominant(SvgTextSpan span)
    {
        SvgNode? node = span;
        while (node is not null)
        {
            switch (node.Style.Shape.DominantBaseline)
            {
                case CssValueKeyword.Auto:
                    return null;
                case CssValueKeyword.NoChange:
                case CssValueKeyword.ResetSize:
                    node = node.OuterNode;
                    break;
                case CssValueKeyword.UseScript:
                case CssValueKeyword.Alphabetic:
                    return SvgBaseline.Alphabetic;
                case CssValueKeyword.Middle:
                    return SvgBaseline.XMiddle;
                case CssValueKeyword.Hanging:
                    return SvgBaseline.Hanging;
                case CssValueKeyword.Central:
                    return SvgBaseline.Central;
                case CssValueKeyword.TextBeforeEdge:
                    return SvgBaseline.TextTop;
                case CssValueKeyword.TextAfterEdge:
                    return SvgBaseline.TextBottom;
                case CssValueKeyword.Ideographic:
                    return SvgBaseline.Ideographic;
                case CssValueKeyword.Mathematical:
                    return SvgBaseline.Mathematical;
                default:
                    throw new InvalidOperationException("The value of the property \"dominant-baseline\" is not defined.");
            }
        }

        return null;
    }

    // Vertical lines of text usually have their baseline in the middle.
    public static SvgBaseline FindUsed(SvgTextSpan span)
    {
        var usual = span.Style.HasCentralBaseline
            ? SvgBaseline.Central
            : SvgBaseline.Alphabetic;
        return FindDominant(span) ?? usual;
    }

    // How far the element and those around it move the text down
    public static LayoutUnit FindShift(SvgTextSpan span)
    {
        var shift = LayoutUnit.Zero;
        for (var current = span; current is not null; current = current.ParentSpan)
        {
            shift += FindOwnShift(current) + FindAlignment(current);
            if (current.ParentSpan is { } parent)
            {
                shift -= FindAlignment(parent);
            }
        }

        return shift;
    }

    private static LayoutUnit FindOwnShift(SvgTextSpan span)
    {
        var shift = span.Style.Geometry.BaselineShift;
        var metrics = span.Metrics;
        var height = (metrics.Ascent + metrics.Descent).ToSingle();
        if (!shift.IsKeyword)
        {
            // The percentage relates to a whole number of pixels.
            var fontSize = MathF.Floor(span.ScaledStyle.Font.FontSize + 0.5f) / span.Scale;
            var zoom = span.Style.EffectiveZoom;
            return LayoutUnit.FromPixels(-shift.ToSingle(fontSize * zoom) / zoom * span.Scale);
        }

        return shift.Keyword switch
        {
            CssValueKeyword.Baseline => LayoutUnit.Zero,
            CssValueKeyword.Sub => LayoutUnit.FromPixels(height / 2),
            CssValueKeyword.Super => LayoutUnit.FromPixels(-height / 2),
            _ => throw new InvalidOperationException("The value of the property \"baseline-shift\" is not defined."),
        };
    }

    // The distance between the usual line of the element and the one that has to meet the line of
    // its parent
    private static LayoutUnit FindAlignment(SvgTextSpan span)
    {
        var usual = FindUsed(span);
        var aligned = span.Style.Geometry.AlignmentBaseline switch
        {
            CssValueKeyword.Auto or CssValueKeyword.Baseline => usual,
            CssValueKeyword.BeforeEdge or CssValueKeyword.TextBeforeEdge => SvgBaseline.TextTop,
            CssValueKeyword.Middle => SvgBaseline.XMiddle,
            CssValueKeyword.Central => SvgBaseline.Central,
            CssValueKeyword.AfterEdge or CssValueKeyword.TextAfterEdge => SvgBaseline.TextBottom,
            CssValueKeyword.Ideographic => SvgBaseline.Ideographic,
            CssValueKeyword.Alphabetic => SvgBaseline.Alphabetic,
            CssValueKeyword.Hanging => SvgBaseline.Hanging,
            CssValueKeyword.Mathematical => SvgBaseline.Mathematical,
            _ => throw new InvalidOperationException("The value of the property \"alignment-baseline\" is not defined."),
        };
        return aligned == usual
            ? LayoutUnit.Zero
            : GetAscent(span.Metrics, usual) - GetAscent(span.Metrics, aligned);
    }
}
