using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Positions;
using HyperText.Painting.Geometry;
using HyperText.Painting.Pages;
using HyperText.Painting.Planes;

namespace HyperText.Controls.Accessibility;

// The places of all boxes and texts on a page, in pixels of the screen.
internal sealed class PageAreas
{
    private readonly Dictionary<LayoutNode, PaintRect> _boxes = [];
    private readonly Dictionary<LayoutNode, List<TextArea>> _texts = [];
    private readonly Dictionary<LayoutNode, BoxFragment> _cells = [];

    private PageAreas()
    {
    }

    public static PageAreas Create(RenderedPage page)
    {
        var areas = new PageAreas();
        areas.AddBox(page.Root, default, PlaneTransform.Container);
        return areas;
    }

    // The area of a box, or of everything in an inline element. The result is null if the node is not on the page.
    public PaintRect? Find(LayoutNode node)
    {
        if (_boxes.TryGetValue(node, out var box))
        {
            return box;
        }

        if (node is LayoutText)
        {
            return FindText(new TextPiece(node, new TextRange(0, int.MaxValue)));
        }

        if (node is not LayoutContainer container || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return null;
        }

        PaintRect? area = null;
        foreach (var child in container.Children)
        {
            area = Unite(area, Find(child));
        }

        return area;
    }

    // The area of the lines that contain a piece of text
    public PaintRect? FindText(TextPiece piece)
    {
        PaintRect? area = null;
        foreach (var text in _texts.GetValueOrDefault(piece.Node) ?? [])
        {
            if (text.Characters.Start < piece.Characters.End && text.Characters.End > piece.Characters.Start)
            {
                area = Unite(area, text.Rect);
            }
        }

        return area;
    }

    // The result of the layout for a table cell, or null if the cell is not on the page
    public BoxFragment? FindCell(LayoutNode cell)
    {
        return _cells.GetValueOrDefault(cell);
    }

    public static PaintRect? Unite(PaintRect? first, PaintRect? second)
    {
        if (first is not { } firstRect)
        {
            return second;
        }

        return second is { } secondRect
            ? firstRect.Unite(secondRect)
            : first;
    }

    private void AddBox(BoxFragment box, PhysicalOffset offset, PlaneTransform outerPlane)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var rect = new PhysicalRect(offset, box.Size);
        var plane = outerPlane.Enter(box, offset);
        var matrix = plane.FlatMatrix;
        AddArea(box.Node, PaintRect.FromExactRect(rect).Transform(matrix));
        if (box.Node is LayoutTableCell)
        {
            _cells[box.Node] = box;
        }

        foreach (var child in box.Children)
        {
            AddBox(child.Fragment, offset + child.Offset, plane);
        }

        foreach (var item in box.Lines)
        {
            switch (item.Kind)
            {
                case LineItemKind.Line:
                case LineItemKind.Annotation:
                case LineItemKind.GeneratedText:
                    break;
                case LineItemKind.Text:
                    AddText(item, PaintRect.FromExactRect(item.Rect.Move(offset)).Transform(matrix));
                    break;
                case LineItemKind.Box when item.Box is { IsInlineBox: false } innerBox:
                    AddBox(innerBox, offset + item.Rect.Offset, plane);
                    break;
                case LineItemKind.Box:
                    AddArea(item.Node, PaintRect.FromExactRect(item.Rect.Move(offset)).Transform(matrix));
                    break;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }
        }
    }

    private void AddArea(LayoutNode node, PaintRect area)
    {
        _boxes[node] = _boxes.TryGetValue(node, out var other)
            ? other.Unite(area)
            : area;
    }

    private void AddText(LineItem item, PaintRect area)
    {
        if (!_texts.TryGetValue(item.Node, out var areas))
        {
            areas = [];
            _texts.Add(item.Node, areas);
        }

        areas.Add(new TextArea(item.Characters, area));
    }

    private readonly struct TextArea
    {
        public TextRange Characters { get; }

        public PaintRect Rect { get; }

        public TextArea(TextRange characters, PaintRect rect)
        {
            Characters = characters;
            Rect = rect;
        }
    }
}
