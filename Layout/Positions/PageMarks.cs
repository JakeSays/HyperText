using System.Collections.Generic;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Positions;

// All marked parts of a page: the selection, and the results of a search.
internal sealed class PageMarks
{
    private readonly Dictionary<LayoutNode, List<PageMark>> _marks = [];
    private readonly HashSet<LayoutNode> _images = [];

    // All boxes around the marks, so the painter can leave out the rest of the page.
    private readonly HashSet<LayoutNode> _containers = [];

    // The box with the caret, or null
    private LayoutNode? _caretBox;

    public bool IsEmpty => _containers.Count == 0;

    // The place of the caret in its box
    public PhysicalRect Caret { get; private set; }

    public void Add(LayoutBlock block, TextRange range, MarkKind kind)
    {
        if (!_marks.TryGetValue(block, out var marks))
        {
            marks = [];
            _marks.Add(block, marks);
            AddContainers(block);
        }

        marks.Add(new PageMark(range, kind));
    }

    public void AddImage(LayoutReplaced image)
    {
        _images.Add(image);
        AddContainers(image);
    }

    public void SetCaret(LayoutNode box, PhysicalRect rect)
    {
        _caretBox = box;
        Caret = rect;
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

    public bool ContainsImage(LayoutNode node)
    {
        return _images.Contains(node);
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
