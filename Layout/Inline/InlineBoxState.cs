// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// An element that is open at the current place of the line, or the line itself.
internal sealed class InlineBoxState
{
    private readonly FontProvider _fonts;
    private readonly bool _hasCentralBaseline;

    // The first part of the line that belongs to the element
    public int Start { get; set; }

    // The start tag, or null for the line.
    public InlineItem? Item { get; set; }

    public ComputedStyle Style { get; private set; }

    // The height of the content above and below the baseline, and the same for the text of the
    // element alone.
    public LineMetrics Metrics { get; set; } = LineMetrics.Empty;

    public LineMetrics TextMetrics { get; private set; } = LineMetrics.Empty;

    public LayoutUnit TextTop { get; private set; }

    public LayoutUnit TextHeight { get; private set; }

    public bool HasStartEdge { get; set; }

    public bool HasEndEdge { get; set; }

    // Whether the element has both edges in each of its lines.
    public bool HasClonedEdges => NeedsFragment && Style.Border.BoxDecorationBreak is CssValueKeyword.Clone;

    public BoxStrut Margins { get; set; }

    public BoxStrut Borders { get; set; }

    public BoxStrut Padding { get; set; }

    // Whether all fonts of the text count for the height, and not only the first one. This is the
    // case for "line-height: normal".
    public bool CountsAllFonts { get; private set; }

    public bool NeedsFragment { get; set; }

    // The content that aligns with the top or bottom of this element, so its place depends on the
    // rest of the content.
    public List<PendingContent> Pending { get; } = [];

    public InlineBoxState(FontProvider fonts, ComputedStyle style, bool hasCentralBaseline)
    {
        _fonts = fonts;
        _hasCentralBaseline = hasCentralBaseline;
        Style = style;
    }

    public void SetStyle(ComputedStyle style)
    {
        Style = style;
    }

    // Adds the height of a line. It can come from another style, but the font is always that of the
    // box.
    public void AddTextMetrics(ComputedStyle? lineStyle = null)
    {
        var style = lineStyle ?? Style;
        var font = _fonts.GetMetrics(Style);
        var metrics = font.GetLineMetrics(_hasCentralBaseline);
        TextTop = -metrics.Ascent;
        TextHeight = metrics.Height;
        metrics.Add(metrics.GetLeading(style.GetLineHeight(font, Style.Font.FontSize)));
        TextMetrics = metrics;
        Unite(metrics);
        CountsAllFonts = style.Text.LineHeight.IsKeyword;
    }

    // The style can be that of a text such as "wbr", which does not have a state of its own.
    public void EnsureTextMetrics(ComputedStyle? style = null)
    {
        if (TextMetrics.IsEmpty)
        {
            AddTextMetrics(style);
        }
    }

    public void ResetTextMetrics()
    {
        Metrics = LineMetrics.Empty;
        TextMetrics = LineMetrics.Empty;
        TextTop = LayoutUnit.Zero;
        TextHeight = LayoutUnit.Zero;
    }

    // Some characters can be from other fonts, which can be higher than the first one. As in
    // Chrome, the baseline is that of the element here, even if the block has another one.
    public void AddFonts(ShapedText shape)
    {
        var hasCentralBaseline = Style.HasCentralBaseline;
        FontMetrics? previous = null;
        foreach (var part in shape.Parts)
        {
            if (part.Run.Metrics is not { } font || font == previous)
            {
                continue;
            }

            var metrics = font.GetLineMetrics(hasCentralBaseline);
            metrics.Add(metrics.GetLeading(font.LineSpacing));
            Unite(metrics);
            previous = font;
        }
    }

    public void Unite(LineMetrics metrics)
    {
        var sum = Metrics;
        sum.Unite(metrics);
        Metrics = sum;
    }

    public void MoveMetrics(LayoutUnit distance)
    {
        if (Metrics.IsEmpty)
        {
            return;
        }

        var metrics = Metrics;
        metrics.Move(distance);
        Metrics = metrics;
    }

    // The height of the letters alone. The line spacing is not included.
    public LineMetrics GetFontMetrics()
    {
        return _fonts.GetMetrics(Style).GetLineMetrics(_hasCentralBaseline);
    }

    // The lower edge of the letters. In vertical lines, Chromium does not round this one to whole
    // pixels.
    public LayoutUnit GetTextBottom()
    {
        var metrics = GetFontMetrics();
        return _hasCentralBaseline
            ? metrics.Height / 2
            : metrics.Descent;
    }

    public float GetXHeight()
    {
        return _fonts.GetMetrics(Style).XHeight;
    }
}
