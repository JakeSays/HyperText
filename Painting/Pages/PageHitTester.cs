// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Svg;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Effects;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Layers;
using Std.Html.Painting.Svg;
using Std.Html.Style;

namespace Std.Html.Painting.Pages;

// Finds what is at a point of a page, for example under the mouse. The search goes through the page in the order of drawing, and
// what is drawn last is on top.
internal sealed class PageHitTester
{
    private readonly SvgScene _shapes;

    private PageHitTester(SvgScene shapes)
    {
        _shapes = shapes;
    }

    // What is at the point, which is in pixels of the screen. Outside of everything else, this is the page itself.
    public static PageHit Find(RenderedPage page, Vector2 point)
    {
        return new PageHitTester(page.Shapes).FindInLayer(new PaintLayer(page.Root, default, null, null), HitPoint.Create(point), true)
            ?? new PageHit(page.Root.Node, page.Root, point);
    }

    // The same for HTML in an SVG image. The point is in the coordinates of its box.
    public static PageHit? FindInForeignObject(SvgForeignObject element, HitPoint point, SvgScene shapes)
    {
        return new PageHitTester(shapes).FindInBoxLayer(new PaintLayer(element.Box, element.Offset, null, null), point, true, false);
    }

    private PageHit? FindInLayer(PaintLayer layer, HitPoint point, bool isPage = false)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack() || !IsInside(layer.Clips, point))
        {
            return null;
        }

        var isStackingContext = isPage || layer.IsStackingContext;
        if (isStackingContext && layer.Node is LayoutBox && StackingRules.HasTransform(layer.Node.Style))
        {
            // A box that is turned to its edge cannot be hit.
            var matrix = TransformFactory.Create(layer.Node.Style, new PhysicalRect(layer.Offset, layer.Box.Size));
            if (point.TransformBack(matrix) is not { } innerPoint)
            {
                return null;
            }

            point = innerPoint;
        }

        if (layer.ItemIndex is null && !isPage && BoxClips.FindClip(layer.Box, layer.Offset) is { } clip && !point.Touches(clip.Rect))
        {
            return null;
        }

        return IsInsideClipPath(layer, point)
            ? FindInBoxLayer(layer, point, isStackingContext, isPage)
            : null;
    }

    private bool IsInsideClipPath(PaintLayer layer, HitPoint point)
    {
        var style = layer.Node.Style;
        if (layer.Node.Source is not Element element
            || layer.Node.PseudoElement is not null
            || style.Effect.ClipPath is CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial })
        {
            return true;
        }

        var box = layer.Box;
        var rect = new PhysicalRect(layer.Offset, box.Size);
        if (layer.ItemIndex is { } index)
        {
            var item = box.Lines[index];
            box = item.Box!;
            rect = item.Rect.Move(layer.Offset);
        }

        return new ClipHitTester(_shapes).IsInside(new BoxEffectTarget(element, style, rect, box.Borders, box.Padding, null), point.Point);
    }

    private PageHit? FindInBoxLayer(PaintLayer layer, HitPoint point, bool isStackingContext, bool isPage)
    {
        var children = isStackingContext
            ? LayerCollector.Collect(layer)
            : [];
        for (var i = children.Count - 1; i >= 0 && children[i].Index >= 0; i--)
        {
            if (FindInLayer(children[i], point) is { } hit)
            {
                return hit;
            }
        }

        var contentHit = layer.ItemIndex is { } itemIndex
            ? FindInInlineBox(layer.Box, layer.Offset, itemIndex, point, PaintPhase.Foreground)
                ?? FindInInlineBox(layer.Box, layer.Offset, itemIndex, point, PaintPhase.Floats)
                ?? FindInInlineBox(layer.Box, layer.Offset, itemIndex, point, PaintPhase.BlockBackgrounds)
            : FindInAllPhases(layer.Box, layer.Offset, point);
        if (contentHit is not null)
        {
            return contentHit;
        }

        for (var i = children.Count - 1; i >= 0; i--)
        {
            if (children[i].Index < 0 && FindInLayer(children[i], point) is { } hit)
            {
                return hit;
            }
        }

        return layer.ItemIndex is null && !isPage
            ? FindBox(layer.Box, layer.Offset, point)
            : null;
    }

    private PageHit? FindInAllPhases(BoxFragment box, PhysicalOffset offset, HitPoint point)
    {
        return FindInContent(box, offset, point, PaintPhase.Foreground)
            ?? FindInContent(box, offset, point, PaintPhase.Floats)
            ?? FindInContent(box, offset, point, PaintPhase.BlockBackgrounds);
    }

    // Only the box itself, and not its content. The mouse goes through boxes that do not belong to an element, and through the rows of
    // a table.
    private PageHit? FindBox(BoxFragment box, PhysicalOffset offset, HitPoint point)
    {
        if (box.Node is LayoutTableSection or LayoutTableRow || box.Node is { IsAnonymous: true } and not LayoutBlock { IsBlockInInline: true })
        {
            return null;
        }

        var rect = new PhysicalRect(offset, box.Size);
        var hit = CreateHit(box.Node, box, offset, point);
        if (box.Node.Source is SvgRootElement svg && FindShape(svg, box, rect, hit, point) is { } shapeHit)
        {
            return shapeHit;
        }

        if (!point.Touches(PaintRect.FromExactRect(rect)) || !AcceptsMouse(box.Style) || !IsInsideBorder(box.Style, rect, point))
        {
            return null;
        }

        if (box.Node.Source is ImageElement image && ImageMaps.FindArea(image, hit.Point / box.Style.EffectiveZoom) is { } area)
        {
            return hit.WithElement(area, _shapes.Styles.GetStyle(area).Style);
        }

        return hit;
    }

    // Shapes can also be outside of the box of their image.
    private PageHit? FindShape(SvgRootElement element, BoxFragment box, PhysicalRect rect, PageHit hit, HitPoint point)
    {
        var content = PaintRect.FromExactRect(rect.Shrink(box.Borders + box.Padding));
        var style = box.Style;
        var isClipped = style.Box.OverflowX is not CssValueKeyword.Visible || style.Box.OverflowY is not CssValueKeyword.Visible;
        return isClipped && !content.Contains(point.Point)
            ? null
            : new SvgHitTester(_shapes).Find(element, point.Move(-content.TopLeft), hit);
    }

    // Whether the mouse can hit a box. Its content can have another value of the property.
    private static bool AcceptsMouse(ComputedStyle style)
    {
        return style.Text.Visibility is CssValueKeyword.Visible && style.User.PointerEvents is not CssValueKeyword.None;
    }

    private static PageHit CreateHit(LayoutNode node, BoxFragment box, PhysicalOffset offset, HitPoint point)
    {
        return new PageHit(node, box, point.Point - new Vector2(offset.Left.ToSingle(), offset.Top.ToSingle()));
    }

    private PageHit? FindInContent(BoxFragment box, PhysicalOffset offset, HitPoint point, PaintPhase phase)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return null;
        }

        if (BoxClips.FindOverflowClip(box, offset) is { } clip && !point.Touches(clip))
        {
            return null;
        }

        // Lines are drawn after the boxes.
        if (FindInItems(box, offset, box.Node, 0, box.Lines.Length, point, phase) is { } lineHit)
        {
            return lineHit;
        }

        for (var i = box.Children.Length - 1; i >= 0; i--)
        {
            var child = box.Children[i];
            if (FindInChild(child.Fragment, offset + child.Offset, point, phase) is { } hit)
            {
                return hit;
            }
        }

        return null;
    }

    private PageHit? FindInChild(BoxFragment box, PhysicalOffset offset, HitPoint point, PaintPhase phase)
    {
        if (StackingRules.IsLayer(box.Node))
        {
            return null;
        }

        if (box.Node.IsFloating || StackingRules.IsAtomic(box))
        {
            var ownPhase = box.Node.IsFloating
                ? PaintPhase.Floats
                : PaintPhase.Foreground;
            return phase == ownPhase
                ? FindInAllPhases(box, offset, point) ?? FindBox(box, offset, point)
                : null;
        }

        var isDrawn = phase is PaintPhase.BlockBackgrounds || (phase is PaintPhase.Foreground && box.Node is LayoutReplaced);
        return FindInContent(box, offset, point, phase) ?? (isDrawn ? FindBox(box, offset, point) : null);
    }

    // The items are in the order of drawing, so the last one that fits is on top. The container is the node that has the box with
    // these items.
    private PageHit? FindInItems(
        BoxFragment block,
        PhysicalOffset offset,
        LayoutNode container,
        int start,
        int end,
        HitPoint point,
        PaintPhase phase)
    {
        PageHit? result = null;
        LayoutNode? previousNode = null;
        var i = start;
        while (i < end)
        {
            var item = block.Lines[i];
            if (phase is PaintPhase.Foreground && item.Kind is not LineItemKind.Line)
            {
                result = FindElementWithoutBox(block, offset, container, previousNode, i, end, point) ?? result;
                previousNode = item.Node;
            }

            if (!item.IsHidden)
            {
                result = FindInItem(block, offset, i, point, phase) ?? result;
            }

            i += item.DescendantCount + 1;
        }

        return result;
    }

    private PageHit? FindInItem(BoxFragment block, PhysicalOffset offset, int index, HitPoint point, PaintPhase phase)
    {
        var item = block.Lines[index];
        switch (item.Kind)
        {
            case LineItemKind.Line:
                return FindInItems(block, offset, block.Node, index + 1, index + 1 + item.DescendantCount, point, phase);
            case LineItemKind.Text:
            case LineItemKind.GeneratedText:
                // The area of a text consists of whole pixels.
                return phase is PaintPhase.Foreground
                    && AcceptsMouse(item.Style)
                    && point.Touches(PaintRect.Snap(item.Rect.Move(offset)))
                    ? CreateHit(item.Node, block, offset, point)
                    : null;
            case LineItemKind.Box when item.Box!.IsInlineBox:
                return StackingRules.IsLayer(item.Node)
                    ? null
                    : FindInInlineBox(block, offset, index, point, phase);
            case LineItemKind.Box:
                return FindInChild(item.Box!, offset + item.Rect.Offset, point, phase);
            default:
                throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
        }
    }

    // An inline element that lacks a box covers the exact area of its texts, which can be a fraction of a pixel larger. This finds the
    // innermost of those that start with the item.
    private static PageHit? FindElementWithoutBox(
        BoxFragment block,
        PhysicalOffset offset,
        LayoutNode container,
        LayoutNode? previousNode,
        int start,
        int end,
        HitPoint point)
    {
        for (var node = block.Lines[start].Node.Parent; node is LayoutInline inline && inline != container; node = node.Parent)
        {
            if (previousNode is not null && IsInside(previousNode, inline))
            {
                break;
            }

            if (AcceptsMouse(inline.Style) && TouchesContent(block, offset, inline, start, end, point))
            {
                return CreateHit(inline, block, offset, point);
            }
        }

        return null;
    }

    private static bool TouchesContent(BoxFragment block, PhysicalOffset offset, LayoutInline inline, int start, int end, HitPoint point)
    {
        var i = start;
        while (i < end && IsInside(block.Lines[i].Node, inline))
        {
            var item = block.Lines[i];
            if (!item.IsHidden && point.Touches(PaintRect.FromExactRect(item.Rect.Move(offset))))
            {
                return true;
            }

            i += item.DescendantCount + 1;
        }

        return false;
    }

    private static bool IsInside(LayoutNode node, LayoutInline inline)
    {
        for (var parent = node.Parent; parent is LayoutInline; parent = parent.Parent)
        {
            if (parent == inline)
            {
                return true;
            }
        }

        return false;
    }

    private PageHit? FindInInlineBox(BoxFragment block, PhysicalOffset offset, int index, HitPoint point, PaintPhase phase)
    {
        var item = block.Lines[index];
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return null;
        }

        if (FindInItems(block, offset, item.Node, index + 1, index + 1 + item.DescendantCount, point, phase) is { } hit)
        {
            return hit;
        }

        var rect = item.Rect.Move(offset);
        return phase is PaintPhase.Foreground
            && !item.Box!.HasOnlyBlock
            && AcceptsMouse(item.Style)
            && point.Touches(PaintRect.FromExactRect(rect))
            && IsInsideBorder(item.Style, rect, point)
            ? CreateHit(item.Node, block, offset, point)
            : null;
    }

    // The mouse goes through the corners of a box if they are round.
    private static bool IsInsideBorder(ComputedStyle style, PhysicalRect rect, HitPoint point)
    {
        return !BorderShapes.HasRadius(style) || point.Touches(BorderShapes.GetBorder(style, rect, BoxSides.All));
    }

    private static bool IsInside(ClipChain? clips, HitPoint point)
    {
        for (var clip = clips; clip is not null; clip = clip.Parent)
        {
            if (!point.Touches(clip.Shape))
            {
                return false;
            }
        }

        return true;
    }
}
