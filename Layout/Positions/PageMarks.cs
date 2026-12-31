using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Positions;

// All marked parts of a page: the selection, and the results of a search.
internal sealed class PageMarks
{
    private readonly Dictionary<LayoutNode, List<PageMark>> _marks = [];

    // Boxes that are marked as a whole, such as images
    private readonly HashSet<LayoutNode> _boxes = [];

    // All boxes around the marks, so the painter can leave out the rest of the page.
    private readonly HashSet<LayoutNode> _containers = [];

    // The box with the caret, or null
    private LayoutNode? _caretBox;

    public bool IsEmpty => _containers.Count == 0;

    // The place of the caret in its box
    public PhysicalRect Caret { get; private set; }

    // Whether the letters are on top of the caret, if this covers one of them.
    public bool IsCaretBehindText { get; private set; }

    // The drawing is the box of the SVG image that contains the block, or null for all other
    // blocks.
    public void Add(LayoutBlock block, TextRange range, MarkKind kind, LayoutNode? drawing = null)
    {
        if (!_marks.TryGetValue(block, out var marks))
        {
            marks = [];
            _marks.Add(block, marks);
            AddContainers(drawing ?? block);
        }

        // The painter draws the marks one after the other, and later kinds have to be on top.
        var index = marks.Count;
        while (index >= 1 && marks[index - 1].Kind > kind)
        {
            index--;
        }

        marks.Insert(index, new PageMark(range, kind));
    }

    public void AddBox(LayoutBox box)
    {
        _boxes.Add(box);
        AddContainers(box);
    }

    public void SetCaret(LayoutNode box, PhysicalRect rect, bool isBehindText = false)
    {
        _caretBox = box;
        Caret = rect;
        IsCaretBehindText = isBehindText;
        AddContainers(box);
    }

    public bool HasCaret(LayoutNode box)
    {
        return box == _caretBox;
    }

    public List<PageMark>? FindMarks(LayoutNode block)
    {
        return _marks.GetValueOrDefault(block);
    }

    // Whether the whole box is marked.
    public bool ContainsBox(LayoutNode node)
    {
        return _boxes.Contains(node);
    }

    // Whether the box contains anything that is marked.
    public bool Touches(LayoutNode box)
    {
        return _containers.Contains(box);
    }

    private void AddContainers(LayoutNode node)
    {
        var current = node;
        while (current is not null && _containers.Add(current))
        {
            current = current.Parent;
        }
    }
}
