// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Scrolling;

// The corner of a box where its two scroll bars would meet, and where the user can change the size of some boxes
internal static class ScrollCorner
{
    private const float ResizerSize = 15;

    // Whether the user can change the size of the box.
    public static bool HasResizer(BoxFragment box)
    {
        return box.Style.Rare.Resize is not CssValueKeyword.None
            && box is { Node: LayoutBlock, IsInlineBox: false }
            && box.Style.IsScrollContainer;
    }

    // Whether the scroll bars have to end before the corner.
    public static bool IsFree(BoxFragment box)
    {
        return box.Scrollbars is Scrollbars.Both || (box.Scrollbars is not Scrollbars.None && HasResizer(box));
    }

    // The place of the corner in whole pixels of the screen, even if it does not matter for the scroll bars
    public static PaintRect FindPlace(BoxFragment box, PhysicalOffset offset)
    {
        var rect = PaintRect.Snap(new PhysicalRect(offset, box.Size));
        var node = (LayoutBox)box.Node;
        var hasVertical = box.Scrollbars.HasFlag(Scrollbars.Vertical);
        var hasHorizontal = box.Scrollbars.HasFlag(Scrollbars.Horizontal);
        int width;
        int height;
        if (HasFixedSize(box, node) || !(hasVertical || hasHorizontal))
        {
            width = ScrollbarRules.Round(ResizerSize * node.Tree.ScreenScale);
            height = width;
        }
        else
        {
            var verticalThickness = ScrollbarRules.FindThickness(node, false);
            var horizontalThickness = ScrollbarRules.FindThickness(node, true);
            width = hasVertical
                ? verticalThickness
                : horizontalThickness;
            height = hasHorizontal
                ? horizontalThickness
                : verticalThickness;
        }

        var left = ScrollbarRules.IsVerticalLeft(box.Style)
            ? rect.Left + box.Borders.Left.ToInteger()
            : rect.Right - box.Borders.Right.ToInteger() - width;
        return PaintRect.FromSize(left, rect.Bottom - box.Borders.Bottom.ToInteger() - height, width, height);
    }

    // Scroll bars on top of the content can be too thin for the resizer.
    private static bool HasFixedSize(BoxFragment box, LayoutBox node)
    {
        return ScrollbarRules.IsOverlay(node) && HasResizer(box) && ScrollbarRules.FindPartStyle(node, CssPseudoElement.Resizer) is null;
    }
}
