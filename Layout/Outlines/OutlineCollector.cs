// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Layers;
using HyperText.Layout.Planes;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Outlines;

// Finds the rectangles that the outline of an element surrounds. The ring around the element with
// the focus also includes everything that is inside of the element, even if this is larger.
internal sealed class OutlineCollector
{
    private readonly List<PhysicalRect> _rects = [];
    private readonly bool _includesContent;

    private OutlineCollector(bool includesContent)
    {
        _includesContent = includesContent;
    }

    // Whether an element with this style has an outline.
    public static bool IsVisible(ComputedStyle style)
    {
        var border = style.Border;
        return style.Text.Visibility is CssValueKeyword.Visible && border.OutlineStyle switch
        {
            CssValueKeyword.None or CssValueKeyword.Hidden => false,
            CssValueKeyword.Auto => true,
            _ => border.OutlineWidth >= 1,
        };
    }

    public static List<PhysicalRect> Find(BoxFragment box, PhysicalOffset offset)
    {
        var collector = Create(box.Node);
        collector.AddWithLinks(box, offset, false);
        return collector._rects;
    }

    // The same for an inline element, with all of its lines. The offset is that of the block with
    // the lines.
    public static List<PhysicalRect> FindInLines(BoxFragment block, PhysicalOffset offset, LayoutNode node)
    {
        var collector = Create(node);
        collector.AddInline(block, offset, node, collector.IsLink(node));
        return collector._rects;
    }

    // Everything that belongs to a link: its box, and the content that hangs over the edges
    public static List<PhysicalRect> FindLinkAreas(BoxFragment box, PhysicalOffset offset)
    {
        var collector = new OutlineCollector(true);
        collector.Add(box, offset, true);
        return collector._rects;
    }

    // The same for an inline element
    public static List<PhysicalRect> FindLinkAreas(BoxFragment block, PhysicalOffset offset, LayoutNode node)
    {
        var collector = new OutlineCollector(true);
        collector.AddInline(block, offset, node, true);
        return collector._rects;
    }

    // Whether an inline element starts with this item. It has one for each line.
    public static bool IsFirstPart(BoxFragment block, int index)
    {
        var node = block.Lines[index].Node;
        for (var i = 0; i < index; i++)
        {
            if (block.Lines[i].Node == node && block.Lines[i].Kind is LineItemKind.Box)
            {
                return false;
            }
        }

        return true;
    }

    private static OutlineCollector Create(LayoutNode node)
    {
        return new OutlineCollector(node.Style.Border.OutlineStyle is CssValueKeyword.Auto);
    }

    // Whether boxes with an absolute position in the element count as well.
    private bool IsLink(LayoutNode node)
    {
        return _includesContent && node is { Source: AnchorElement, PseudoElement: null };
    }

    private void AddWithLinks(BoxFragment box, PhysicalOffset offset, bool includesAbsolute)
    {
        Add(box, offset, includesAbsolute || IsLink(box.Node));
    }

    private void Add(BoxFragment box, PhysicalOffset offset, bool includesAbsolute)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (box.Node is not LayoutBox { IsAnonymousBlock: true })
        {
            _rects.Add(new PhysicalRect(offset, box.Size));
        }

        var isClipped = box.Style.HasClippedOverflow && box.Node is LayoutBox { IsWindowScroller: false };
        if (!_includesContent || isClipped)
        {
            return;
        }

        AddItems(box, offset, 0, box.Lines.Length, includesAbsolute);
        foreach (var child in box.Children)
        {
            if (includesAbsolute || !child.Fragment.Node.IsAbsolute)
            {
                AddDescendant(box, offset, child.Fragment, offset + child.Offset, includesAbsolute);
            }
        }
    }

    private void AddInline(BoxFragment block, PhysicalOffset offset, LayoutNode node, bool includesAbsolute)
    {
        for (var i = 0; i < block.Lines.Length; i++)
        {
            var item = block.Lines[i];
            if (item.Node != node || item.Box is not { IsInlineBox: true } box)
            {
                continue;
            }

            var isPoint = item.Rect.Size.Width == LayoutUnit.Zero && item.Rect.Size.Height == LayoutUnit.Zero;
            if (!isPoint && !box.HasOnlyBlock)
            {
                _rects.Add(item.Rect.Move(offset));
            }

            AddItems(block, offset, i + 1, i + 1 + item.DescendantCount, includesAbsolute);
        }

        if (!includesAbsolute || _rects.Count == 0)
        {
            return;
        }

        foreach (var child in block.Children)
        {
            if (child.Fragment.Node.IsAbsolute && FindContainer(child.Fragment.Node) == node)
            {
                AddDescendant(block, offset, child.Fragment, offset + child.Offset, true);
            }
        }
    }

    // The next element around a box that its position relates to
    private static LayoutNode? FindContainer(LayoutNode node)
    {
        LayoutNode? container = node.Parent;
        while (container is not null and not LayoutInline { ContainsAbsoluteBoxes: true } and not LayoutBox { ContainsAbsoluteBoxes: true })
        {
            container = container.Parent;
        }

        return container;
    }

    private void AddItems(BoxFragment block, PhysicalOffset offset, int start, int end, bool includesAbsolute)
    {
        var i = start;
        while (i < end)
        {
            var item = block.Lines[i];
            i++;
            switch (item.Kind)
            {
                case LineItemKind.Line:
                case LineItemKind.Annotation:
                    break;
                case LineItemKind.Text:
                case LineItemKind.GeneratedText:
                    if (_includesContent)
                    {
                        _rects.Add(item.Rect.Move(offset));
                    }

                    break;
                case LineItemKind.Box:
                    if (item.Box!.IsInlineBox)
                    {
                        AddInnerInline(block, offset, i - 1, includesAbsolute);
                    }
                    else
                    {
                        AddDescendant(block, offset, item.Box, offset + item.Rect.Offset, includesAbsolute);
                    }

                    i += item.DescendantCount;
                    break;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }
        }
    }

    // The lines of the outer element already include the text of an inner one, but not its images
    // and blocks.
    private void AddInnerInline(BoxFragment block, PhysicalOffset offset, int index, bool includesAbsolute)
    {
        var item = block.Lines[index];
        if (StackingRules.IsLayer(item.Node))
        {
            if (IsFirstPart(block, index))
            {
                AddInline(block, offset, item.Node, includesAbsolute);
            }

            return;
        }

        var end = index + 1 + item.DescendantCount;
        for (var i = index + 1; i < end; i++)
        {
            var inner = block.Lines[i];
            if (inner.Kind is not LineItemKind.Box)
            {
                continue;
            }

            if (inner.Box!.IsInlineBox)
            {
                AddInnerInline(block, offset, i, includesAbsolute);
            }
            else
            {
                AddDescendant(block, offset, inner.Box, offset + inner.Rect.Offset, includesAbsolute);
            }

            i += inner.DescendantCount;
        }
    }

    // The parent is the box around the descendant.
    private void AddDescendant(BoxFragment parent, PhysicalOffset parentOffset, BoxFragment box, PhysicalOffset offset, bool includesAbsolute)
    {
        if (box.Node is LayoutListMarker)
        {
            return;
        }

        if (!StackingRules.IsLayer(box.Node))
        {
            AddWithLinks(box, offset, includesAbsolute);
            return;
        }

        var start = _rects.Count;
        Add(box, offset, includesAbsolute);
        if (!StackingRules.HasTransform(box.Style))
        {
            return;
        }

        var matrix = PlaneTransform.FindMatrix(parent, parentOffset, box, offset);
        for (var i = start; i < _rects.Count; i++)
        {
            _rects[i] = PaintRect.FromExactRect(_rects[i]).Transform(matrix).ToPhysicalRect();
        }
    }
}
