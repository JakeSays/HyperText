using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pages;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Positions;

// Finds the texts in a part of a page, for example in the window. This only visits the boxes that
// are in this part, which matters for large documents.
internal sealed class VisibleTextFinder
{
    private readonly PaintRect _area;
    private readonly List<Dom.Text> _texts = [];

    private VisibleTextFinder(PhysicalRect area)
    {
        _area = PaintRect.FromExactRect(area);
    }

    // All texts of the blocks with lines in the area, in the order of the boxes. Some of them can
    // be just outside the area.
    public static List<Dom.Text> Find(BoxFragment page, PhysicalRect area)
    {
        var finder = new VisibleTextFinder(area);
        finder.Visit(page, default);
        return finder._texts;
    }

    private void Visit(BoxFragment box, PhysicalOffset offset)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        foreach (var child in box.Children)
        {
            var childOffset = offset + child.Offset;
            if (IsVisible(child.Fragment, childOffset))
            {
                Visit(child.Fragment, childOffset);
            }
        }

        if (box.Node is LayoutBlock { HasLines: true } block)
        {
            AddTexts(block);
        }

        foreach (var item in box.Lines)
        {
            if (item.Box is { IsInlineBox: false } atomicBox)
            {
                Visit(atomicBox, offset + item.Rect.Offset);
            }
        }
    }

    // The content of a box can be larger than the box itself. A box with layers counts as visible,
    // because these can be anywhere.
    private bool IsVisible(BoxFragment box, PhysicalOffset offset)
    {
        var rect = PaintRect.FromExactRect(new PhysicalRect(offset, box.Size));
        if (rect.Intersects(_area))
        {
            return true;
        }

        if (!box.LacksLayers)
        {
            return !box.Style.HasClippedOverflow;
        }

        var content = PageMeasurer.FindContentArea(box);
        return !content.IsEmpty && content.Move(offset.Left.ToSingle(), offset.Top.ToSingle()).Intersects(_area);
    }

    private void AddTexts(LayoutBlock block)
    {
        Dom.Text? last = null;
        foreach (var unit in block.InlineContent.Map.Units)
        {
            if (unit.Node is Dom.Text text && text != last)
            {
                _texts.Add(text);
                last = text;
            }
        }
    }
}
