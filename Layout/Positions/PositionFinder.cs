// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Runtime.CompilerServices;
using HyperText.Css.Properties;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Positions;

// Finds the position in the document that is closest to a point, for example when the user selects
// text with the mouse.
internal static class PositionFinder
{
    // A point is a rectangle with the size of one pixel.
    public static readonly PhysicalSize Pixel = new(LayoutUnit.FromPixels(1), LayoutUnit.FromPixels(1));

    // The point starts at the corner of the box. The result is null if the box does not contain any
    // content of the document.
    public static DomPosition? Find(BoxFragment box, PhysicalOffset point)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return null;
        }

        if (box.Node is LayoutReplaced)
        {
            return FindBesideImage(box, point, LayoutUnit.Zero, box.Style.Direction.ToLogical(box.Size).Block, box.Style.Direction.IsRightToLeft);
        }

        if (!box.Lines.IsEmpty)
        {
            return FindInLines(box, point) ?? FindStart(box.Node);
        }

        if (box.Node is LayoutTable && HasSource(box.Node) && FindBesideTable(box, point) is { } position)
        {
            return position;
        }

        // As in Chrome, a flexbox with at most one element counts as a usual block.
        var isSimpleFlexbox = box.Node is LayoutBlock { Kind: LayoutBoxKind.Flex, Source: Element element, PseudoElement: null }
            && element.FirstElementChild == element.LastElementChild;
        return isSimpleFlexbox || HasStackedBlocks(box.Node)
            ? FindInBlocks(box, point)
            : FindInClosestChild(box, point);
    }

    // The same for a text that is at the point. The box contains the lines.
    public static DomPosition? FindInText(LayoutText text, BoxFragment box, PhysicalOffset point)
    {
        for (var i = 0; i < box.Lines.Length; i += box.Lines[i].DescendantCount + 1)
        {
            // Texts can be outside of their line.
            if (new LinePositionFinder(box, i).FindInText(text, point) is { } position)
            {
                return position;
            }
        }

        return Find(box, point);
    }

    // The first position in an element, or the one before it if it cannot contain a position.
    public static DomPosition? FindStart(LayoutNode node)
    {
        if (node is not { Source: { } source, PseudoElement: null })
        {
            return FindNearby(node);
        }

        return CanContainPosition(node)
            ? new DomPosition(source, 0)
            : FindBeside(source, true);
    }

    public static DomPosition? FindEnd(LayoutNode node)
    {
        if (node is not { Source: { } source, PseudoElement: null })
        {
            return FindNearby(node);
        }

        return CanContainPosition(node)
            ? new DomPosition(source, source.GetLength())
            : FindBeside(source, false);
    }

    public static DomPosition? FindBeside(Node node, bool isBefore)
    {
        if (node.Parent is null)
        {
            return null;
        }

        return isBefore
            ? DomPosition.GetBefore(node)
            : DomPosition.GetAfter(node);
    }

    // The top, the bottom and the direction are those of the line around the image.
    public static DomPosition? FindBesideImage(BoxFragment box, PhysicalOffset point, LayoutUnit top, LayoutUnit bottom, bool isRightToLeft)
    {
        if (box.Node is not { Source: { } source, PseudoElement: null })
        {
            return null;
        }

        var direction = new CssWritingDirection(box.Style.Direction.WritingMode, isRightToLeft);
        var place = direction.ToLogical(point, box.Size, default);
        if (place.Block < top)
        {
            return FindBeside(source, true);
        }

        if (place.Block >= bottom)
        {
            return FindBeside(source, false);
        }

        return FindBeside(source, place.Inline <= direction.ToLogical(box.Size).Inline / 2);
    }

    private static bool CanContainPosition(LayoutNode node)
    {
        return node is not LayoutReplaced
            && node.Source is not (InputElement or TextAreaElement or SelectElement or MeterElement or ProgressElement or LineBreakElement)
            && node.Source is not HorizontalRuleElement { FirstChild: null };
    }

    // A box that is not in the document uses the content after it, or else before it, or else the
    // element around it.
    private static DomPosition? FindNearby(LayoutNode node)
    {
        var child = node;
        while (child.Parent is { } parent)
        {
            var index = parent.Children.IndexOf(child);
            if (FindFirstWithSource(child, false) is { } inside)
            {
                return FindStart(inside);
            }

            for (var i = index + 1; i < parent.Children.Count; i++)
            {
                if (FindFirstWithSource(parent.Children[i], true) is { } following)
                {
                    return FindStart(following);
                }
            }

            for (var i = index - 1; i >= 0; i--)
            {
                if (FindLastWithSource(parent.Children[i]) is { } preceding)
                {
                    return FindEnd(preceding);
                }
            }

            if (HasSource(parent))
            {
                return FindStart(parent);
            }

            child = parent;
        }

        return null;
    }

    // Whether the content of a box consists of lines, or of blocks below each other. The items of a
    // flexbox and the parts of a formula can be anywhere.
    private static bool HasStackedBlocks(LayoutNode node)
    {
        return node is LayoutBlock { Kind: not (LayoutBoxKind.Flex or LayoutBoxKind.Grid) } and not LayoutFormula { IsTextual: false };
    }

    private static bool HasSource(LayoutNode node)
    {
        return node is { Source: not null, PseudoElement: null };
    }

    private static LayoutNode? FindFirstWithSource(LayoutNode node, bool includesNode)
    {
        if (includesNode && HasSource(node))
        {
            return node;
        }

        if (node is LayoutContainer container and not LayoutReplaced && RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            foreach (var child in container.Children)
            {
                if (FindFirstWithSource(child, true) is { } result)
                {
                    return result;
                }
            }
        }

        return null;
    }

    private static LayoutNode? FindLastWithSource(LayoutNode node)
    {
        if (node is LayoutContainer container and not LayoutReplaced && RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            for (var i = container.Children.Count - 1; i >= 0; i--)
            {
                if (FindLastWithSource(container.Children[i]) is { } result)
                {
                    return result;
                }
            }
        }

        return HasSource(node)
            ? node
            : null;
    }

    // Only points outside of the table are at one of its ends.
    private static DomPosition? FindBesideTable(BoxFragment table, PhysicalOffset point)
    {
        var left = table.Style.Direction.HasReversedBlocks
            ? table.Size.Width - point.Left
            : point.Left;
        var isOutside = left < LayoutUnit.Zero
            || left > table.Size.Width
            || point.Top < LayoutUnit.Zero
            || point.Top > table.Size.Height;
        if (!isOutside)
        {
            return null;
        }

        return left <= table.Size.Width / 2
            ? FindStart(table.Node)
            : FindEnd(table.Node);
    }

    // Blocks are below each other, so the first one that ends below the point counts, or else the
    // last one.
    private static DomPosition? FindInBlocks(BoxFragment box, PhysicalOffset point)
    {
        var direction = box.Style.Direction;
        var place = direction.ToLogical(point, box.Size, default);
        FragmentLink? candidate = null;
        foreach (var child in box.Children)
        {
            if (!IsUsualCandidate(child.Fragment))
            {
                continue;
            }

            candidate = child;
            var end = direction.ToLogical(new PhysicalRect(child.Offset, child.Fragment.Size), box.Size).BlockEnd;
            if (place.Block < end || (direction.HasReversedBlocks && place.Block == end))
            {
                break;
            }
        }

        return candidate is { } found
            ? Find(found.Fragment, point - found.Offset)
            : FindInClosestChild(box, point);
    }

    private static bool IsUsualCandidate(BoxFragment box)
    {
        return box.Size.Height > LayoutUnit.Zero && box.Node.IsVisible && !box.Node.IsFloatingOrAbsolute;
    }

    private static DomPosition? FindInClosestChild(BoxFragment box, PhysicalOffset point)
    {
        FragmentLink? closest = null;
        var shortestDistance = double.PositiveInfinity;
        var hasUsualCandidate = false;
        foreach (var child in box.Children)
        {
            var isUsual = IsUsualCandidate(child.Fragment);
            if (!isUsual)
            {
                // Other boxes only count if nothing better exists.
                var isEmpty = child.Fragment.Children.IsEmpty && !HasStackedBlocks(child.Fragment.Node);
                if (hasUsualCandidate || !child.Fragment.Node.IsVisible || isEmpty)
                {
                    continue;
                }
            }

            var rect = new PhysicalRect(child.Offset, child.Fragment.Size);
            var horizontal = FindDistance(point.Left, rect.Left, rect.Right).ToDouble();
            var vertical = FindDistance(point.Top, rect.Top, rect.Bottom).ToDouble();
            var distance = (horizontal * horizontal) + (vertical * vertical);
            if (distance == 0)
            {
                closest = child;
                break;
            }

            if (distance < shortestDistance || (isUsual && !hasUsualCandidate))
            {
                shortestDistance = distance;
                closest = child;
                hasUsualCandidate = isUsual;
            }
        }

        return closest is { } found
            ? Find(found.Fragment, point - found.Offset)
            : FindStart(box.Node);
    }

    private static LayoutUnit FindDistance(LayoutUnit place, LayoutUnit start, LayoutUnit end)
    {
        var placeEnd = place + Pixel.Width;
        if (start > place)
        {
            return start - place;
        }

        return placeEnd > end
            ? placeEnd - end
            : LayoutUnit.Zero;
    }

    private static DomPosition? FindInLines(BoxFragment box, PhysicalOffset point)
    {
        var direction = box.Style.Direction;
        var place = direction.ToLogical(new PhysicalRect(point, Pixel), box.Size).Offset.Block;
        LinePositionFinder? lineBefore = null;
        LinePositionFinder? lineAfter = null;
        var endBefore = LayoutUnit.Minimum;
        var startAfter = LayoutUnit.Maximum;
        for (var i = 0; i < box.Lines.Length; i += box.Lines[i].DescendantCount + 1)
        {
            // Only the lines that are closer than all others need a search.
            var rect = direction.ToLogical(box.Lines[i].Rect, box.Size);
            var isAfter = place < rect.Offset.Block;
            var isBefore = !isAfter && place >= rect.BlockEnd;
            if ((isAfter && rect.Offset.Block >= startAfter) || (isBefore && rect.BlockEnd <= endBefore))
            {
                continue;
            }

            var line = new LinePositionFinder(box, i);
            if (!line.HasContent)
            {
                continue;
            }

            if (isAfter)
            {
                startAfter = rect.Offset.Block;
                lineAfter = line;
            }
            else if (isBefore)
            {
                endBefore = rect.BlockEnd;
                lineBefore = line;
            }
            else if (line.FindClosest(point) is { } position)
            {
                return position;
            }
        }

        if (!box.Node.Tree.UsesLineEdges)
        {
            return lineAfter?.FindClosest(point) ?? lineBefore?.FindClosest(point);
        }

        return lineAfter?.FindStart() ?? lineBefore?.FindEnd();
    }
}
