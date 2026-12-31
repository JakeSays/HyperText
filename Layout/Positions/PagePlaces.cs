// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Planes;
using HyperText.Layout.Svg;
using HyperText.Layout.Tables;

namespace HyperText.Layout.Positions;

// The places of all elements and texts on a finished page, like those of "getClientRects" in
// browsers. Transformations count, in contrast to the places in the layout. All of them are in
// pixels of the screen.
internal sealed class PagePlaces
{
    // A part of a text in one line
    private readonly struct TextPlace
    {
        public LineItem Item { get; }

        // The block with the line
        public LayoutNode Block { get; }

        // The corner of the block
        public PhysicalOffset Offset { get; }

        // From these coordinates to those of the page
        public Matrix4x4 Matrix { get; }

        public PaintRect Rect => Transform(PaintRect.FromExactRect(Item.Rect.Move(Offset)), Matrix);

        public TextPlace(LineItem item, LayoutNode block, PhysicalOffset offset, Matrix4x4 matrix)
        {
            Item = item;
            Block = block;
            Offset = offset;
            Matrix = matrix;
        }
    }

    // A text in an SVG image
    private readonly struct ShapeTextPlace
    {
        public SvgText Text { get; }

        // From the coordinates around the text to those of the page
        public Matrix4x4 Matrix { get; }

        public ShapeTextPlace(SvgText text, Matrix4x4 matrix)
        {
            Text = text;
            Matrix = matrix;
        }
    }

    private readonly LayoutTree _tree;
    private readonly SvgScene _scene;
    private readonly PageText _text;

    // An inline element has a place in each line, and a box can have several ones in columns.
    private readonly Dictionary<LayoutNode, List<PaintRect>> _boxes = [];

    // The key is the box of the text.
    private readonly Dictionary<LayoutNode, List<TextPlace>> _texts = [];

    // The elements of SVG images
    private readonly Dictionary<Element, PaintRect> _shapes = [];

    // The key is the block with the characters of the text.
    private readonly Dictionary<LayoutNode, ShapeTextPlace> _shapeTexts = [];

    // The fragment is the box of the window, and the scene contains the SVG images of the page.
    public PagePlaces(LayoutTree tree, BoxFragment root, SvgScene scene, PageText text)
    {
        _tree = tree;
        _scene = scene;
        _text = text;
        AddBox(root, default, PlaneTransform.Container, Matrix4x4.Identity);
    }

    // The list is empty if the element does not have a box.
    public List<PaintRect> Find(Element element)
    {
        // In Chrome, only ranges have a place for this element.
        return element.Tag is HtmlTag.Wbr
            ? []
            : FindParts(element);
    }

    // The smallest rectangle around each element that has a box or a shape
    public Dictionary<Element, PaintRect> FindAllBounds()
    {
        var result = new Dictionary<Element, PaintRect>(_shapes);
        foreach (var node in _text.BoxedNodes)
        {
            if (node is Element element && !_shapes.ContainsKey(element) && Unite(Find(element)) is { } bounds)
            {
                result.Add(element, bounds);
            }
        }

        return result;
    }

    // The places of all texts between two positions, and those of all elements that are completely
    // between them. An element inside of such a one does not count, but its texts do.
    public List<PaintRect> Find(DomPosition start, DomPosition end)
    {
        var result = new List<PaintRect>();
        var firstOutside = FindEnd(end);
        var selectedElements = new HashSet<Node>();
        var enclosedElements = new HashSet<Node>();
        for (var node = FindStart(start); node is not null && node != firstOutside; node = node.GetNext(_tree.Document))
        {
            if (node is Element element)
            {
                var parent = element.Parent;
                var isParentSelected = parent is not null && selectedElements.Contains(parent);
                if (!isParentSelected && (element.Contains(start.Node) || element.Contains(end.Node)))
                {
                    continue;
                }

                selectedElements.Add(element);

                // An element that lacks a box, for example because of "display: contents", does not
                // enclose anything.
                if (isParentSelected && ((parent is Element outer && HasBox(outer)) || enclosedElements.Contains(parent!)))
                {
                    enclosedElements.Add(element);
                    continue;
                }

                result.AddRange(FindParts(element));
            }
            else if (node is Dom.Text text)
            {
                var textStart = node == start.Node
                    ? start.Offset
                    : 0;
                var textEnd = node == end.Node
                    ? end.Offset
                    : text.Length;
                AddTextRects(text, textStart, textEnd, result);
            }
        }

        return result;
    }

    // The same for the content between two positions. If all rectangles are empty, this is the
    // first one, as in Chrome.
    public static PaintRect? UniteContent(List<PaintRect> rects)
    {
        var result = Unite(rects);
        return result is { IsEmpty: true }
            ? rects[0]
            : result;
    }

    // The smallest rectangle around all parts of an element, or null if there are none. If all of
    // them are empty, this is the last one, as in Chrome.
    public static PaintRect? Unite(List<PaintRect> rects)
    {
        PaintRect? result = null;
        foreach (var rect in rects)
        {
            if (result is not { IsEmpty: false } previous)
            {
                result = rect;
            }
            else if (!rect.IsEmpty)
            {
                result = previous.Unite(rect);
            }
        }

        return result;
    }

    private bool HasBox(Element element)
    {
        return _shapes.ContainsKey(element) || _text.FindBox(element) is not null;
    }

    private List<PaintRect> FindParts(Element element)
    {
        if (_shapes.TryGetValue(element, out var shape))
        {
            return [shape];
        }

        if (_text.FindBox(element) is not { } node)
        {
            return [];
        }

        if (_texts.TryGetValue(node, out var lineBreaks))
        {
            return lineBreaks.ConvertAll(static place => place.Rect);
        }

        if (node is not LayoutInline { NeedsFragment: false } inline)
        {
            return _boxes.GetValueOrDefault(node) ?? [];
        }

        // Nothing of such an element is visible itself, so the lines only contain its content. If
        // it is empty, it has a box anyway.
        var result = new List<PaintRect>(_boxes.GetValueOrDefault(node) ?? []);
        if (result.Count == 0)
        {
            AddContent(inline, inline, result);
        }

        // If the content is invisible, the place is the corner of the block, as in Chrome.
        if (result.Count == 0 && inline.FindContainingBox() is { } block && _boxes.TryGetValue(block, out var blocks))
        {
            var corner = blocks[0].TopLeft;
            result.Add(new PaintRect(corner.X, corner.Y, corner.X, corner.Y));
        }

        return result;
    }

    // Adds the places of everything inside of an inline element. The annotations of a ruby text do
    // not belong to its place.
    private void AddContent(LayoutInline element, LayoutInline start, List<PaintRect> rects)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        foreach (var child in element.Children)
        {
            if (child.IsFloatingOrAbsolute || (element == start && start.IsRuby && child is LayoutInline { IsRubyAnnotation: true }))
            {
                continue;
            }

            if (_texts.TryGetValue(child, out var texts))
            {
                foreach (var text in texts)
                {
                    rects.Add(text.Rect);
                }
            }
            else if (_boxes.TryGetValue(child, out var boxes))
            {
                rects.AddRange(boxes);
            }
            else if (child is LayoutInline inline)
            {
                AddContent(inline, start, rects);
            }
        }
    }

    private Node? FindStart(DomPosition start)
    {
        if (start.Node is not ContainerNode container)
        {
            return start.Node;
        }

        if (FindChild(container, start.Offset) is { } child)
        {
            return child;
        }

        return start.Offset == 0
            ? container
            : container.GetNextSkippingChildren(_tree.Document);
    }

    // The first node after the end
    private Node? FindEnd(DomPosition end)
    {
        return end.Node is ContainerNode container && FindChild(container, end.Offset) is { } child
            ? child
            : end.Node.GetNextSkippingChildren(_tree.Document);
    }

    private static Node? FindChild(ContainerNode container, int index)
    {
        var child = container.FirstChild;
        for (var i = 0; i < index && child is not null; i++)
        {
            child = child.NextSibling;
        }

        return child;
    }

    private void AddTextRects(Dom.Text text, int start, int end, List<PaintRect> rects)
    {
        var range = _text.FindParts(text);
        if (range.IsEmpty)
        {
            return;
        }

        // The first letter can be in another block.
        if (_text.FindLetter(text) is { } letter && start < letter.NodeEnd)
        {
            AddPartRects(letter, start, Math.Min(end, letter.NodeEnd), rects);
            if (end <= letter.NodeEnd)
            {
                return;
            }

            start = letter.NodeEnd;
        }

        AddPartRects(_text.Parts[range.Start], start, end, rects);
    }

    private void AddPartRects(PageTextPart part, int start, int end, List<PaintRect> rects)
    {
        if (part.Content is not { } content)
        {
            return;
        }

        var range = part.FindRange(start, end);
        if (_shapeTexts.TryGetValue(content.Block, out var shapeText))
        {
            AddShapeTextRects(shapeText, content, range, rects);
            return;
        }

        // An empty range at the end of a line is also at the start of the next one. Such places
        // only count if others are missing.
        var emptyRects = new List<PaintRect>();
        var hasRect = false;
        var isEndIncluded = false;
        foreach (var place in _texts.GetValueOrDefault(part.Box) ?? [])
        {
            var item = place.Item;
            if (place.Block != content.Block)
            {
                continue;
            }

            var rect = item.Rect;
            var isEmpty = false;
            if (item.Kind is LineItemKind.Text)
            {
                var characters = item.Characters;
                if (range.Start > characters.End || range.End < characters.Start || (item.IsLineBreak && range.IsEmpty))
                {
                    isEndIncluded = false;
                    continue;
                }

                isEndIncluded = characters.End <= range.End;
                var usedRange = new TextRange(Math.Max(range.Start, characters.Start), Math.Min(range.End, characters.End));
                isEmpty = usedRange.IsEmpty;
                rect = FindCharacters(item, usedRange, content.Text);
            }
            else if (!isEndIncluded)
            {
                // A hyphen belongs to the character before it.
                continue;
            }

            var pageRect = Transform(PaintRect.FromExactRect(rect.Move(place.Offset)), place.Matrix);
            if (isEmpty)
            {
                emptyRects.Add(pageRect);
            }
            else
            {
                rects.Add(pageRect);
                hasRect = true;
            }
        }

        if (!hasRect)
        {
            rects.AddRange(emptyRects);
        }
    }

    // The place of some characters of a line. The range is that in the text of the block.
    private static PhysicalRect FindCharacters(LineItem item, TextRange range, string text)
    {
        if (item.Shape is not { } shape)
        {
            return item.Rect;
        }

        var direction = item.Style.Direction.LineDirection;
        var size = direction.ToLogical(item.Rect.Size);
        var first = FindEdge(range.Start);
        var last = FindEdge(range.End);
        var left = LayoutUnit.Min(first, last);
        var right = LayoutUnit.Max(first, last);
        var rect = new LogicalRect(new LogicalOffset(left, LayoutUnit.Zero), new LogicalSize(right - left, size.Block));
        return direction.ToPhysical(rect, item.Rect.Size).Move(item.Rect.Offset);

        LayoutUnit FindEdge(int character)
        {
            if (character <= item.Characters.Start)
            {
                return shape.IsRightToLeft
                    ? size.Inline
                    : LayoutUnit.Zero;
            }

            if (character >= item.Characters.End)
            {
                return shape.IsRightToLeft
                    ? LayoutUnit.Zero
                    : size.Inline;
            }

            return shape.GetCaretPosition(character, text);
        }
    }

    // The same for the text of an SVG image
    private static void AddShapeTextRects(ShapeTextPlace place, InlineContent content, TextRange range, List<PaintRect> rects)
    {
        var emptyRects = new List<PaintRect>();
        var hasRect = false;
        foreach (var fragment in place.Text.Fragments)
        {
            if (fragment.FindArea(range, content.Text, true) is not { } area)
            {
                continue;
            }

            var rect = Transform(area, new Matrix4x4(fragment.FindLineTransform(out _) * place.Text.Transform) * place.Matrix);
            if (range.Start < fragment.Shape.End && range.End > fragment.Shape.Start)
            {
                rects.Add(rect);
                hasRect = true;
            }
            else
            {
                emptyRects.Add(rect);
            }
        }

        if (!hasRect)
        {
            rects.AddRange(emptyRects);
        }
    }

    // The plane leads to the page or to the HTML in an SVG image, and the matrix from there to the
    // page.
    private void AddBox(BoxFragment box, PhysicalOffset offset, PlaneTransform outerPlane, Matrix4x4 outerMatrix)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var plane = outerPlane.Enter(box, offset);
        var matrix = plane.Matrix * outerMatrix;
        var rect = new PhysicalRect(offset, box.Size);
        AddRect(box.Node, rect, matrix);
        foreach (var child in box.Children)
        {
            AddBox(child.Fragment, offset + child.Offset, plane, outerMatrix);
        }

        foreach (var item in box.Lines)
        {
            AddLineItem(item, box.Node, offset, plane, outerMatrix);
        }

        if (box.Table is { } table)
        {
            AddColumns(box, table, offset, matrix);
        }

        if (box.Node is LayoutReplaced { Source: SvgRootElement svg })
        {
            var corner = rect.Shrink(box.Borders + box.Padding).Offset;
            var root = _scene.GetRoot(svg);
            var origin = Matrix3x2.CreateTranslation(corner.Left.ToSingle(), corner.Top.ToSingle());
            AddShapes(root, new Matrix4x4(root.Transform * origin) * matrix);
        }
    }

    private void AddLineItem(LineItem item, LayoutNode block, PhysicalOffset offset, PlaneTransform plane, Matrix4x4 outerMatrix)
    {
        switch (item.Kind)
        {
            case LineItemKind.Box when item.Box is { IsInlineBox: false } box:
                AddBox(box, offset + item.Rect.Offset, plane, outerMatrix);
                break;
            case LineItemKind.Box:
                AddRect(item.Node, item.Rect.Move(offset), plane.Matrix * outerMatrix);
                break;
            case LineItemKind.Text:
            case LineItemKind.GeneratedText:
                // The node of an ellipsis is the block.
                if (item.Node is LayoutText)
                {
                    if (!_texts.TryGetValue(item.Node, out var places))
                    {
                        places = [];
                        _texts.Add(item.Node, places);
                    }

                    places.Add(new TextPlace(item, block, offset, plane.Matrix * outerMatrix));
                }

                break;
            case LineItemKind.Line:
            case LineItemKind.Annotation:
                break;
            default:
                throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
        }
    }

    // A column does not have a box, so its height is that of all rows.
    private void AddColumns(BoxFragment box, TableParts table, PhysicalOffset offset, Matrix4x4 matrix)
    {
        if (table.ColumnBoxes.IsEmpty)
        {
            return;
        }

        PhysicalRect? rows = null;
        foreach (var child in box.Children)
        {
            if (child.Fragment.Node is LayoutTableSection)
            {
                var section = new PhysicalRect(child.Offset, child.Fragment.Size);
                rows = rows?.UniteEvenIfEmpty(section) ?? section;
            }
        }

        if (rows is not { } area)
        {
            return;
        }

        var direction = box.Style.Direction;
        var logicalArea = direction.ToLogical(area, box.Size);
        foreach (var column in table.ColumnBoxes)
        {
            var corner = new LogicalOffset(logicalArea.Offset.Inline + column.Offset, logicalArea.Offset.Block);
            var rect = new LogicalRect(corner, new LogicalSize(column.Size, logicalArea.Size.Block));
            AddRect(column.Column, direction.ToPhysical(rect, box.Size).Move(offset), matrix);
        }
    }

    // The matrix leads from the content of the container to the page.
    private void AddShapes(SvgContainer container, Matrix4x4 matrix)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        foreach (var node in container.Children)
        {
            var nodeMatrix = new Matrix4x4(node.Transform) * matrix;
            if (node is SvgForeignObject foreignObject)
            {
                var boxMatrix = new Matrix4x4(foreignObject.BoxTransform) * nodeMatrix;
                AddBox(foreignObject.Box, foreignObject.Offset, PlaneTransform.Container, boxMatrix);
                continue;
            }

            _shapes.TryAdd(node.Element, Transform(node.Place, nodeMatrix));
            if (node is SvgText text)
            {
                _shapeTexts.TryAdd(text.Block, new ShapeTextPlace(text, matrix));
                AddSpans(text.Root, nodeMatrix);
            }
            else if (node is SvgContainer inner and not { Element: SvgUseElement })
            {
                // The content of "use" is a copy. Its elements have their own places, or none at
                // all.
                AddShapes(inner, nodeMatrix);
            }
        }
    }

    private void AddSpans(SvgTextSpan span, Matrix4x4 matrix)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        foreach (var content in span.Content)
        {
            if (content is SvgTextSpan inner)
            {
                _shapes.TryAdd(inner.Element, Transform(inner.FindOwnBounds(), matrix));
                AddSpans(inner, matrix);
            }
        }
    }

    private void AddRect(LayoutNode node, PhysicalRect rect, Matrix4x4 matrix)
    {
        if (!_boxes.TryGetValue(node, out var rects))
        {
            rects = [];
            _boxes.Add(node, rects);
        }

        rects.Add(Transform(PaintRect.FromExactRect(rect), matrix));
    }

    // As in Chrome, a corner behind the viewer has the place that the division results in, although
    // nobody can see it.
    private static PaintRect Transform(PaintRect rect, Matrix4x4 matrix)
    {
        if (matrix.IsIdentity)
        {
            return rect;
        }

        ReadOnlySpan<Vector2> corners = [rect.TopLeft, rect.TopRight, rect.BottomRight, rect.BottomLeft];
        var minimum = new Vector2(float.PositiveInfinity);
        var maximum = new Vector2(float.NegativeInfinity);
        foreach (var corner in corners)
        {
            var place = Vector4.Transform(new Vector4(corner, 0, 1), matrix);
            var point = place.W == 0
                ? Vector2.Zero
                : new Vector2(place.X, place.Y) / place.W;
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }

        return new PaintRect(minimum.X, minimum.Y, maximum.X, maximum.Y);
    }
}
