// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Pagination;

// The property "size" of a page
internal static class PageSizes
{
    private const float PixelsPerInch = 96;
    private const float MillimetersPerInch = 25.4f;

    // The size with the margins. Unless the host allows other sizes, the style only decides between
    // portrait and landscape.
    public static PhysicalSize FindSize(ComputedStyle style, PaperSettings settings)
    {
        var paper = settings.PaperSize;
        if (FindFixedSize(style.Column.Size) is not { } size)
        {
            return FindOrientation(style.Column.Size) is { } orientation
                ? Turn(paper, orientation is CssValueKeyword.Landscape)
                : paper;
        }

        if (settings.UsesCssPageSize)
        {
            return size;
        }

        return (size.Width > size.Height) == (paper.Width > paper.Height)
            ? paper
            : Swap(paper);
    }

    // The paper with the longer side in the same direction as in another size
    public static LogicalSize MatchOrientation(LogicalSize paper, LogicalSize size)
    {
        return size.Inline != size.Block && (size.Inline > size.Block) != (paper.Inline > paper.Block)
            ? paper.Swap()
            : paper;
    }

    private static PhysicalSize Turn(PhysicalSize size, bool isLandscape)
    {
        var isWrong = isLandscape
            ? size.Width < size.Height
            : size.Width > size.Height;
        return isWrong
            ? Swap(size)
            : size;
    }

    private static PhysicalSize Swap(PhysicalSize size)
    {
        return new PhysicalSize(size.Height, size.Width);
    }

    // The value is one of "auto", a length for both sides, two lengths, the name of a paper, or an
    // orientation. The latter two can be together.
    private static PhysicalSize? FindFixedSize(CssValue value)
    {
        switch (value)
        {
            case CssNumericValue length:
                var side = LayoutUnit.Round((float)length.Number);
                return new PhysicalSize(side, side);
            case CssListValue { Values: [CssNumericValue width, CssNumericValue height] }:
                return new PhysicalSize(LayoutUnit.Round((float)width.Number), LayoutUnit.Round((float)height.Number));
            case CssListValue { Values: [var paper, CssKeywordValue { Keyword: CssValueKeyword.Landscape }] }:
                return FindFixedSize(paper) is { } size
                    ? Swap(size)
                    : null;
            case CssListValue { Values: [var single] }:
                return FindFixedSize(single);
            case CssKeywordValue keyword:
                return FindPaper(keyword.Keyword);
            default:
                throw new ArgumentException($"The value '{value}' is not a size.", nameof(value));
        }
    }

    private static CssValueKeyword? FindOrientation(CssValue value)
    {
        return value is CssKeywordValue { Keyword: CssValueKeyword.Landscape or CssValueKeyword.Portrait } keyword
            ? keyword.Keyword
            : null;
    }

    private static PhysicalSize? FindPaper(CssValueKeyword name)
    {
        return name switch
        {
            CssValueKeyword.A5 => CreateMetric(148, 210),
            CssValueKeyword.A4 => CreateMetric(210, 297),
            CssValueKeyword.A3 => CreateMetric(297, 420),
            CssValueKeyword.B5 => CreateMetric(176, 250),
            CssValueKeyword.B4 => CreateMetric(250, 353),
            CssValueKeyword.JisB5 => CreateMetric(182, 257),
            CssValueKeyword.JisB4 => CreateMetric(257, 364),
            CssValueKeyword.Letter => CreateInches(8.5f, 11),
            CssValueKeyword.Legal => CreateInches(8.5f, 14),
            CssValueKeyword.Ledger => CreateInches(11, 17),
            _ => null,
        };
    }

    private static PhysicalSize CreateMetric(float width, float height)
    {
        return CreateInches(width / MillimetersPerInch, height / MillimetersPerInch);
    }

    private static PhysicalSize CreateInches(float width, float height)
    {
        return new PhysicalSize(LayoutUnit.Round(width * PixelsPerInch), LayoutUnit.Round(height * PixelsPerInch));
    }
}
