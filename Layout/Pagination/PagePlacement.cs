// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Pagination;

// Where a page is on the paper. A page that is larger than the paper shrinks, and one that is
// smaller is in the middle.
internal sealed class PagePlacement
{
    public PhysicalSize PaperSize { get; }

    // The place of the box of the page on the paper. Its margins are outside of this rectangle.
    public PhysicalRect Rect { get; }

    // How much smaller the page is than its style defines, at most 1
    public float Scale { get; }

    // The margins on the paper. They become smaller together with the page.
    public PhysicalStrut Margins { get; }

    // The size of the content area as the style defines it
    public LogicalSize ContentSize { get; }

    public PagePlacement(LayoutTree tree, ComputedStyle style, PaperSettings settings)
    {
        var direction = style.Direction;
        var size = direction.ToLogical(PageSizes.FindSize(style, settings));

        // The edge that the printer cannot print on is a part of the margins, so it does not matter
        // for the size of the paper.
        var outerSize = new PageBox(tree, style, size, LayoutUnit.Zero).OuterSize;
        var paperSize = settings.UsesCssPageSize
            ? outerSize
            : PageSizes.MatchOrientation(direction.ToLogical(settings.PaperSize), outerSize);
        var unprintableMargin = settings.UnprintableMargin;
        var box = new PageBox(tree, style, size, unprintableMargin);
        ContentSize = box.ContentSize;
        Scale = settings.UsesCssPageSize
            ? 1
            : GetScale(paperSize, box.OuterSize);
        if (Scale < 1 && style.Column.PageMarginSafety is not CssValueKeyword.None)
        {
            // The margins shrink too, so they have to be larger before that.
            unprintableMargin = LayoutUnit.Ceiling(unprintableMargin.ToSingle() / Scale);
            box = new PageBox(tree, style, size, unprintableMargin);
        }

        var rect = settings.UsesCssPageSize
            ? new LogicalRect(new LogicalOffset(box.Margins.InlineStart, box.Margins.BlockStart), box.Size)
            : Center(box, paperSize, GetScale(paperSize, box.OuterSize));

        // Text would be blurred if the page started between two pixels.
        rect = new LogicalRect(
            new LogicalOffset(LayoutUnit.FromPixels(rect.Offset.Inline.ToNearestInteger()), LayoutUnit.FromPixels(rect.Offset.Block.ToNearestInteger())),
            new LogicalSize(LayoutUnit.FromPixels(rect.Size.Inline.ToCeiling()), LayoutUnit.FromPixels(rect.Size.Block.ToCeiling())));
        var margins = new BoxStrut(
            LayoutUnit.Min(box.Margins.InlineStart, rect.Offset.Inline),
            LayoutUnit.Min(box.Margins.InlineEnd, paperSize.Inline - rect.Offset.Inline - rect.Size.Inline),
            LayoutUnit.Min(box.Margins.BlockStart, rect.Offset.Block),
            LayoutUnit.Min(box.Margins.BlockEnd, paperSize.Block - rect.Offset.Block - rect.Size.Block));
        PaperSize = direction.ToPhysical(paperSize);
        Rect = direction.ToPhysical(rect, PaperSize);
        Margins = direction.ToPhysical(margins);
    }

    private static float GetScale(LogicalSize paper, LogicalSize page)
    {
        if (page.IsEmpty)
        {
            return 1;
        }

        var inlineScale = paper.Inline.ToSingle() / page.Inline.ToSingle();
        var blockScale = paper.Block.ToSingle() / page.Block.ToSingle();
        return MathF.Min(1, MathF.Min(inlineScale, blockScale));
    }

    private static LogicalRect Center(PageBox box, LogicalSize paper, float scale)
    {
        var offset = new LogicalOffset(
            Center(box.Margins.InlineStart, paper.Inline, box.OuterSize.Inline, scale),
            Center(box.Margins.BlockStart, paper.Block, box.OuterSize.Block, scale));
        return new LogicalRect(offset, new LogicalSize(box.Size.Inline.Scale(scale), box.Size.Block.Scale(scale)));
    }

    private static LayoutUnit Center(LayoutUnit margin, LayoutUnit paper, LayoutUnit page, float scale)
    {
        return LayoutUnit.FromPixels((margin.ToSingle() * scale) + ((paper.ToSingle() - (page.ToSingle() * scale)) / 2));
    }
}
