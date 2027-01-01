// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Globalization;
using System.Numerics;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Carets;
using HyperText.Editing.Formats;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Painting.Pages;
using HyperText.Style;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Viewer;

// Changing the size of a box with the mouse, usually that of a text area. As in browsers, the new
// size becomes a part of the attribute "style".
internal sealed partial class ViewerController
{
    // The element whose size the user changes, or null
    private HtmlElement? _resizedElement;

    // How far the outer corner of the box is from the mouse
    private PhysicalOffset _resizeDistance;

    private protected override void ShowPointer(PageHit hit, InputModifiers modifiers)
    {
        if (FindResizedBox(hit, HoverPoint, out _) is { } box)
        {
            Host.ShowPointer(FindResizingShape(box));
        }
        else
        {
            base.ShowPointer(hit, modifiers);
        }
    }

    private static PointerShape FindResizingShape(FragmentLink box)
    {

        FindResizedAxes(box.Fragment.Style, out var changesWidth, out var changesHeight);
        if (!changesHeight)
        {
            return PointerShape.ResizeColumn;
        }

        if (!changesWidth)
        {
            return PointerShape.ResizeRow;
        }

        return ScrollbarRules.IsVerticalLeft(box.Fragment.Style)
            ? PointerShape.ResizeBottomLeft
            : PointerShape.ResizeBottomRight;
    }

    // The words "block" and "inline" depend on the direction of the text.
    private static void FindResizedAxes(ComputedStyle style, out bool changesWidth, out bool changesHeight)
    {
        var resize = style.Rare.Resize;
        var widthKeyword = CssValueKeyword.Block;
        var heightKeyword = CssValueKeyword.Inline;
        if (style.Direction.IsHorizontal)
        {
            widthKeyword = CssValueKeyword.Inline;
            heightKeyword = CssValueKeyword.Block;
        }

        changesWidth = resize is CssValueKeyword.Both or CssValueKeyword.Horizontal || resize == widthKeyword;
        changesHeight = resize is CssValueKeyword.Both or CssValueKeyword.Vertical || resize == heightKeyword;
    }

    // The box with a corner for its size at the point, or null
    private FragmentLink? FindResizedBox(PageHit hit, ViewPoint point, out HtmlElement? element)
    {
        element = null;
        if (CurrentPage is not { } page)
        {
            return null;
        }

        var place = FindPlace(point);
        for (Node? node = hit.Element; node is not null; node = node.GetComposedParent())
        {
            if (node is HtmlElement { RenderingData: ElementStyle { Style.Rare.Resize: not CssValueKeyword.None } } candidate
                && page.Text.FindBox(candidate) is LayoutBlock block
                && CaretFinder.FindBox(page.Root, block) is { } box
                && ScrollCorner.HasResizer(box.Fragment)
                && ScrollCorner.FindPlace(box.Fragment, box.Offset).Contains(new Vector2(place.Left.ToSingle(), place.Top.ToSingle())))
            {
                element = candidate;
                return box;
            }
        }

        return null;
    }

    private bool PressResizer(PageHit hit, PointerInput pointer)
    {
        var point = pointer.Position;
        if (FindResizedBox(hit, point, out var element) is not { } box)
        {
            return false;
        }

        _resizedElement = element;
        _resizeDistance = FindOuterCorner(box) - FindPlace(point);
        return true;
    }

    // If the vertical scroll bar is on the left side, the user moves this side.
    private static PhysicalOffset FindOuterCorner(FragmentLink box)
    {
        var size = box.Fragment.Size;
        var left = ScrollbarRules.IsVerticalLeft(box.Fragment.Style)
            ? box.Offset.Left
            : box.Offset.Left + size.Width;
        return new PhysicalOffset(left, box.Offset.Top + size.Height);
    }

    private void DragResizer(HtmlElement element, PointerInput pointer)
    {
        if (FindUpdatedPage() is not { } page || page.Text.FindBox(element) is not LayoutBlock block || CaretFinder.FindBox(page.Root, block) is not { } box)
        {
            return;
        }

        var style = box.Fragment.Style;
        var corner = FindPlace(pointer.Position) + _resizeDistance;
        var grip = ScrollCorner.FindPlace(box.Fragment, box.Offset);
        var width = ScrollbarRules.IsVerticalLeft(style)
            ? box.Offset.Left + box.Fragment.Size.Width - corner.Left
            : corner.Left - box.Offset.Left;
        var height = corner.Top - box.Offset.Top;

        // The user has to find the corner again.
        width = LayoutUnit.Max(width, LayoutUnit.FromPixels(grip.Width));
        height = LayoutUnit.Max(height, LayoutUnit.FromPixels(grip.Height));
        FindResizedAxes(style, out var changesWidth, out var changesHeight);
        changesWidth = changesWidth && width != box.Fragment.Size.Width;
        changesHeight = changesHeight && height != box.Fragment.Size.Height;
        if (!style.IsBorderBox)
        {
            var edges = box.Fragment.Borders + box.Fragment.Padding;
            width = (width - edges.Left - edges.Right).ClampNegativeToZero();
            height = (height - edges.Top - edges.Bottom).ClampNegativeToZero();
        }

        UseField(() =>
        {
            if (changesWidth)
            {
                StyleText.Set(element, "width", FormatLength(width, style));
            }

            if (changesHeight)
            {
                StyleText.Set(element, "height", FormatLength(height, style));
            }
        });
    }

    // The zoom of the control and of the message does not count for the document.
    private static string FormatLength(LayoutUnit length, ComputedStyle style)
    {
        const string Unit = "px";
        return double.Round(length.ToDouble() / style.EffectiveZoom, 0).ToString(CultureInfo.InvariantCulture) + Unit;
    }
}
