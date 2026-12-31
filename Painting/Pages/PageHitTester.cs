// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Borders;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Layers;
using HyperText.Layout.Planes;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Layout.Svg;
using HyperText.Painting.Boxes;
using HyperText.Painting.Effects;
using HyperText.Painting.Scrolling;
using HyperText.Painting.Skia;
using HyperText.Painting.Svg;
using HyperText.Style;
using HyperText.Style.Selectors;

namespace HyperText.Painting.Pages;

// Finds what is at a point of a page, for example under the mouse. The search goes through the page
// in the order of drawing, and what is drawn last is on top.
internal sealed class PageHitTester
{
    private readonly SvgScene _shapes;
    private readonly LayerCollector _layers = new();

    // The plane of the current layer, and the point in the coordinates of its container, or null if
    // the layer does not share its space
    private PlaneTransform _plane = PlaneTransform.Container;
    private HitPoint? _spacePoint;

    // The box of the current layer if other layers are between its text and its background, or null
    private BoxFragment? _coveredBlock;

    private PageHitTester(SvgScene shapes)
    {
        _shapes = shapes;
    }

    // What is at the point, which is in pixels of the screen. Outside of everything else, this is
    // the page itself.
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

    // The point is on the plane of the outer layer, or null if the user looks at the edge of this
    // plane.
    private PageHit? FindInLayer(PaintLayer layer, HitPoint? point, bool isPage = false)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return null;
        }

        if (layer.Kind is PaintLayerKind.Scrollbars)
        {
            return point is not null && IsInside(layer.Clips, point)
                ? FindScrollbar(layer.Box, layer.Offset, point)
                : null;
        }

        _layers.SeparateClips(layer);
        var outerPlane = _plane;
        var outerPoint = _spacePoint;
        PageHit? hit = null;
        if (outerPoint is not null
            && layer.Clips is null
            && EnterLayer(outerPlane, layer) is { IsInSharedSpace: true, HasOwnPlane: true } spacePlane)
        {
            hit = FindOnPlane(layer, spacePlane, outerPoint, isPage);
        }
        else if (point is not null && IsInside(layer.Clips, point))
        {
            hit = FindOnPlane(layer, EnterLayer(outerPlane.StartFromPlane(), layer), point, isPage);
            if (outerPoint is not null)
            {
                hit = hit?.WithDepth(point.FindDepth(outerPlane.Matrix));
            }
        }

        _plane = outerPlane;
        _spacePoint = outerPoint;
        return hit;
    }

    private static PlaneTransform EnterLayer(PlaneTransform outerPlane, PaintLayer layer)
    {
        return layer.Kind is PaintLayerKind.Box
            ? outerPlane.Enter(layer.Box, layer.Offset)
            : outerPlane.Enter(layer.Node);
    }

    // The point is in the coordinates of the container.
    private PageHit? FindOnPlane(PaintLayer layer, PlaneTransform plane, HitPoint containerPoint, bool isPage)
    {
        if (plane.IsSingular)
        {
            return null;
        }

        // A box that is turned to its edge cannot be hit, but others in the same space can.
        var innerPoint = containerPoint.TransformBack(plane.Matrix);
        if (plane.SharesSpace)
        {
            _plane = plane;
            _spacePoint = containerPoint;
            return FindInSpace(layer, plane, innerPoint);
        }

        if (innerPoint is null)
        {
            return null;
        }

        _plane = plane.StartFromPlane();
        _spacePoint = null;
        if (layer.Kind is PaintLayerKind.Box && !isPage && BoxClips.FindClip(layer.Box, layer.Offset) is { } clip && !innerPoint.Touches(clip.Rect))
        {
            return null;
        }

        return IsInsideClipPath(layer, innerPoint)
            ? FindInBoxLayer(layer, innerPoint, isPage || layer.IsStackingContext, isPage, plane.IsHidden)?.WithDepth(innerPoint.FindDepth(plane.Matrix))
            : null;
    }

    // Boxes that share their space can cover each other in any order. The point is null if the user
    // looks at the edge of the box itself.
    private PageHit? FindInSpace(PaintLayer layer, PlaneTransform plane, HitPoint? point)
    {
        PageHit? result = null;
        var children = _layers.Collect(layer);
        for (var i = children.Count - 1; i >= 0 && children[i].Index >= 0; i--)
        {
            result = SelectCloser(result, FindInLayer(children[i], point));
        }

        var ownPoint = plane.IsHidden
            ? null
            : point;
        var depth = ownPoint?.FindDepth(plane.Matrix) ?? 0;
        if (ownPoint is not null)
        {
            result = SelectCloser(result, FindInAllPhases(layer.Box, layer.Offset, ownPoint)?.WithDepth(depth));
        }

        for (var i = children.Count - 1; i >= 0; i--)
        {
            if (children[i].Index < 0)
            {
                result = SelectCloser(result, FindInLayer(children[i], point));
            }
        }

        return ownPoint is null
            ? result
            : SelectCloser(result, FindBox(layer.Box, layer.Offset, ownPoint)?.WithDepth(depth));
    }

    // At the same depth, the first one is on top.
    private static PageHit? SelectCloser(PageHit? first, PageHit? second)
    {
        return first is null || second?.Depth > first.Value.Depth
            ? second
            : first;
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
        if (layer.LineParts is { } lineParts)
        {
            // The first line decides about the clip path of all lines.
            var item = box.Lines[lineParts[0]];
            box = item.Box!;
            rect = item.Rect.Move(layer.Offset);
        }
        else if (layer.Kind is PaintLayerKind.EmptyElement)
        {
            rect = new PhysicalRect(layer.Offset, default);
        }

        var area = new BackgroundArea(rect, box.Borders, box.Padding);
        return new ClipHitTester(_shapes).IsInside(new BoxEffectTarget(element, style, area, null), point.Point);
    }

    // Even if the layer is hidden because of its back, the boxes in it can be visible.
    private PageHit? FindInBoxLayer(PaintLayer layer, HitPoint point, bool isStackingContext, bool isPage, bool isHidden = false)
    {
        var children = isStackingContext
            ? _layers.Collect(layer)
            : [];
        for (var i = children.Count - 1; i >= 0 && children[i].Index >= 0; i--)
        {
            if (FindInLayer(children[i], point) is { } hit)
            {
                return hit;
            }
        }

        var isOutside = isHidden || layer.Kind is PaintLayerKind.EmptyElement || !IsInside(layer.ContentClips, point);
        _coveredBlock = children.Count > 0 && children[0].Index < 0
            ? layer.Box
            : null;
        if (!isOutside && FindInOwnContent(layer, point) is { } contentHit)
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

        return layer.Kind is PaintLayerKind.Box && !isPage && !isOutside
            ? FindBox(layer.Box, layer.Offset, point)
            : null;
    }

    private PageHit? FindInOwnContent(PaintLayer layer, HitPoint point)
    {
        return layer.LineParts is null
            ? FindInAllPhases(layer.Box, layer.Offset, point)
            : FindInLineParts(layer, point, PaintPhase.Foreground)
                ?? FindInLineParts(layer, point, PaintPhase.Floats)
                ?? FindInLineParts(layer, point, PaintPhase.BlockBackgrounds);
    }

    private PageHit? FindInLineParts(PaintLayer layer, HitPoint point, PaintPhase phase)
    {
        var lineParts = layer.LineParts!;
        for (var i = lineParts.Count - 1; i >= 0; i--)
        {
            if (FindInInlineBox(layer.Box, layer.Offset, lineParts[i], point, phase) is { } hit)
            {
                return hit;
            }
        }

        return null;
    }

    private PageHit? FindInAllPhases(BoxFragment box, PhysicalOffset offset, HitPoint point)
    {
        return FindInContent(box, offset, point, PaintPhase.Foreground)
            ?? FindInContent(box, offset, point, PaintPhase.Floats)
            ?? FindInContent(box, offset, point, PaintPhase.BlockBackgrounds);
    }

    // Only the box itself, and not its content. The mouse goes through the rows of a table. An
    // anonymous box belongs to the element around it.
    private PageHit? FindBox(BoxFragment box, PhysicalOffset offset, HitPoint point)
    {
        if (!ScrollbarRules.AreOnTop(box) && FindScrollbar(box, offset, point) is { } scrollbarHit)
        {
            return scrollbarHit;
        }

        if (box.Node is LayoutTableSection or LayoutTableRow)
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

        if (box.Node.Source is ImageElement image && AreaFinder.Find(image, hit.Point / box.Style.EffectiveZoom) is { } area)
        {
            return hit.WithElement(area, _shapes.Styles.GetStyle(area).Style);
        }

        return hit;
    }

    private static PageHit? FindScrollbar(BoxFragment box, PhysicalOffset offset, HitPoint point)
    {
        if (box.Scrollbars is Scrollbars.None || !AcceptsMouse(box.Style))
        {
            return null;
        }

        return FindInBar(true) ?? FindInBar(false);

        PageHit? FindInBar(bool isHorizontal)
        {
            if (ScrollbarPlaces.Create(box, offset, isHorizontal) is not { } places)
            {
                return null;
            }

            var part = places.FindPart(point.Point);
            if (part is ScrollbarPart.None)
            {
                return null;
            }

            var hit = new ScrollbarHit(places, part, point.FromPage);
            return new PageHit(box.Node, box, point.Point - new Vector2(offset.Left.ToSingle(), offset.Top.ToSingle()), hit);
        }
    }

    // Shapes can also be outside of the box of their image.
    private PageHit? FindShape(SvgRootElement element, BoxFragment box, PhysicalRect rect, PageHit hit, HitPoint point)
    {
        var content = PaintRect.FromExactRect(rect.Shrink(box.Borders + box.Padding));
        var clip = ClipMargin.EndsAtContent(box)
            ? content
            : BoxClips.FindOverflowClip(box, rect.Offset)?.Rect;
        return clip?.Contains(point.Point) is false
            ? null
            : new SvgHitTester(_shapes).Find(element, point.Move(-content.TopLeft), hit);
    }

    // Whether the mouse can hit a box. Its content can have another value of the property.
    private static bool AcceptsMouse(ComputedStyle style)
    {
        return style.Text.Visibility is CssValueKeyword.Visible && style.User.PointerEvents is not CssValueKeyword.None && !style.IsInert;
    }

    private static PageHit CreateHit(LayoutNode node, BoxFragment box, PhysicalOffset offset, HitPoint point)
    {
        return new PageHit(node, box, point.Point - new Vector2(offset.Left.ToSingle(), offset.Top.ToSingle()));
    }

    private PageHit? FindInContent(BoxFragment box, PhysicalOffset offset, HitPoint point, PaintPhase phase)
    {
        // The placeholder in the box of an image is not a target of its own.
        if (box.Node is LayoutReplaced || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return null;
        }

        if (BoxClips.FindOverflowClip(box, offset) is { } clip && !point.Touches(clip.GetArea()))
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
        if (FindInContent(box, offset, point, phase) is { } hit)
        {
            return hit;
        }

        return isDrawn
            ? FindBox(box, offset, point)
            : null;
    }

    // The items are in the order of drawing, so the last one that fits is on top. The container is
    // the node that has the box with these items.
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
            if (phase is PaintPhase.Foreground && item.Kind is not (LineItemKind.Line or LineItemKind.Annotation))
            {
                if (!IsBlockInInline(item))
                {
                    result = FindElementWithoutBox(block, offset, container, previousNode, i, end, point) ?? result;
                }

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
                var contentHit = FindInItems(block, offset, block.Node, index + 1, index + 1 + item.DescendantCount, point, phase);
                return contentHit is null && phase is PaintPhase.Foreground
                    ? FindLine(block, offset, index, point)
                    : contentHit;
            case LineItemKind.Annotation:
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

    // The empty part of a line belongs to its block, even if the line is outside of it. Boxes
    // behind the block win if there are any.
    private PageHit? FindLine(BoxFragment block, PhysicalOffset offset, int index, HitPoint point)
    {
        var item = block.Lines[index];
        var rect = item.Rect.Move(offset);
        return !item.IsBlockInInline
            && block != _coveredBlock
            && AcceptsMouse(block.Style)
            && point.Touches(PaintRect.FromExactRect(rect))
            && IsInsideBorder(block.Style, rect, point)
            && FindInItems(block, offset, block.Node, index + 1, index + 1 + item.DescendantCount, point, PaintPhase.Floats) is null
            ? CreateHit(block.Node, block, offset, point)
            : null;
    }

    // An inline element that lacks a box covers the exact area of its texts, which can be a
    // fraction of a pixel larger. This finds the innermost of those that start with the item.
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
            if (!item.IsHidden && !IsBlockInInline(item) && point.Touches(PaintRect.FromExactRect(item.Rect.Move(offset))))
            {
                return true;
            }

            i += item.DescendantCount + 1;
        }

        return false;
    }

    // Whether a block interrupts an inline element here. Its background is behind all texts, so it
    // does not belong to the area of the element.
    private static bool IsBlockInInline(LineItem item)
    {
        return item.Node is LayoutBlock { IsBlockInInline: true } || item.Box is { HasOnlyBlock: true };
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

    // The mouse goes through the corners of a box if they are round, and through everything outside
    // of a border with another form.
    private static bool IsInsideBorder(ComputedStyle style, PhysicalRect rect, HitPoint point)
    {
        if (BorderPathPainter.Find(style, rect) is { } path)
        {
            return point.Touches(path.Outer);
        }

        return !BorderShapes.HasRadius(style) || point.Touches(BorderShapes.GetBorder(style, rect, BoxSides.All));
    }

    private static bool IsInside(ClipChain? clips, HitPoint point)
    {
        for (var clip = clips; clip is not null; clip = clip.Parent)
        {
            if (!point.Touches(clip.Clip.GetArea()))
            {
                return false;
            }
        }

        return true;
    }
}
