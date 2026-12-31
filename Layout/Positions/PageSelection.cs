using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Positions;

// The part of a page between two positions, in terms of the layout
internal sealed class PageSelection
{
    // The selected cells if the selection consists of cells of a table, and otherwise null. In an
    // editor, they are a rectangle, so other cells can be between them.
    private readonly List<Element>? _cells;
    private readonly HashSet<Node> _excludedCells = [];

    public PageText Text { get; }

    public PageTextPosition Start { get; }

    public PageTextPosition End { get; }

    public PageSelection(PageText text, PageTextPosition start, PageTextPosition end)
    {
        Text = text;
        Start = start;
        End = end;
    }

    private PageSelection(PageText text, PageTextPosition start, PageTextPosition end, List<Element>? cells, HashSet<Node> excludedCells)
        : this(text, start, end)
    {
        _cells = cells;
        _excludedCells = excludedCells;
    }

    // Selects some cells of a table as a whole. The result is null if they are not on the page.
    public static PageSelection? Create(PageText text, List<Element> cells, HashSet<Node> excludedCells)
    {
        var start = int.MaxValue;
        var end = 0;
        foreach (var cell in cells)
        {
            var parts = text.FindParts(cell);
            if (!parts.IsEmpty)
            {
                start = Math.Min(start, parts.Start);
                end = Math.Max(end, parts.End);
            }
        }

        return start < end
            ? new PageSelection(text, new PageTextPosition(start, 0), new PageTextPosition(end - 1, text.Parts[end - 1].Length), cells, excludedCells)
            : null;
    }

    // The order of the two positions does not matter. The result is null if one of them is not on
    // the page.
    public static PageSelection? Create(PageText text, DomPosition anchor, DomPosition focus)
    {
        if (text.FindPosition(anchor) is not { } first || text.FindPosition(focus) is not { } second)
        {
            return null;
        }

        return first.CompareTo(second) <= 0
            ? new PageSelection(text, first, second)
            : new PageSelection(text, second, first);
    }

    // The same selection after the removal of empty texts at its ends, or null if it is empty.
    // Within a line, the end of a text and the start of the next one are the same place.
    public PageSelection? Shrink()
    {
        var parts = Text.Parts;
        if (Start.Part >= parts.Count)
        {
            return null;
        }

        var start = Start;
        var end = End.Part < parts.Count
            ? End
            : new PageTextPosition(parts.Count - 1, parts[^1].Length);
        while (start.Part < end.Part && start.Offset >= parts[start.Part].Length && AreAdjacent(parts[start.Part], parts[start.Part + 1]))
        {
            start = new PageTextPosition(start.Part + 1, 0);
        }

        while (end.Part > start.Part && end.Offset == 0 && AreAdjacent(parts[end.Part - 1], parts[end.Part]))
        {
            end = new PageTextPosition(end.Part - 1, parts[end.Part - 1].Length);
        }

        return start.CompareTo(end) < 0
            ? new PageSelection(Text, start, end, _cells, _excludedCells)
            : null;
    }

    // Whether a node between the two positions is not selected together with everything in it.
    public bool IsExcluded(Node node)
    {
        return _excludedCells.Contains(node);
    }

    // Whether two parts are beside each other in a line, unless the line wraps there.
    private static bool AreAdjacent(PageTextPart first, PageTextPart second)
    {
        const char LineBreak = '\n';
        if (first.Content is not { } content || second.Content != content)
        {
            return false;
        }

        var start = first.FindRange(0, int.MaxValue).End;
        var end = second.FindRange(0, int.MaxValue).Start;
        return content.Text.AsSpan(start..end).IndexOfAny(LineBreak, InlineItemsBuilder.ObjectReplacement) < 0;
    }

    // The selected characters of a part, as offsets in its node
    public TextRange FindNodeRange(int part)
    {
        if (part < Start.Part || part > End.Part)
        {
            return default;
        }

        var start = part == Start.Part
            ? Start.Offset
            : 0;
        var end = part == End.Part
            ? End.Offset
            : int.MaxValue;
        return new TextRange(start, end);
    }

    // Marks everything between the two positions, apart from what the style excludes. In an SVG
    // image with texts, only these are marked.
    public void AddTo(PageMarks marks, MarkKind kind = MarkKind.Selection)
    {
        if (_cells is not null)
        {
            AddCells(marks, _cells);
            return;
        }

        var ranges = new Dictionary<LayoutBlock, TextRange>();
        for (var i = Start.Part; i < Text.Parts.Count && i <= End.Part; i++)
        {
            var part = Text.Parts[i];
            var nodeRange = FindNodeRange(i);
            if (nodeRange.IsEmpty || !part.Box.Style.IsSelectable)
            {
                continue;
            }

            if (part.Box is LayoutReplaced image && Text.FindParts(part.Node).Length == 1)
            {
                marks.AddBox(image);
            }

            if (Text.FindLetter(part.Node) is { } letter)
            {
                AddRange(ranges, letter, nodeRange);
            }

            AddRange(ranges, part, nodeRange);
        }

        foreach (var (block, range) in ranges)
        {
            marks.Add(block, range, kind, Text.FindDrawing(block));
        }
    }

    // The mark covers the whole cell, so the user also sees that an empty one is selected.
    private void AddCells(PageMarks marks, List<Element> cells)
    {
        foreach (var cell in cells)
        {
            if (Text.FindBox(cell) is LayoutBox box)
            {
                marks.AddBox(box);
            }
        }
    }

    private static void AddRange(Dictionary<LayoutBlock, TextRange> ranges, PageTextPart part, TextRange nodeRange)
    {
        var range = part.FindRange(nodeRange.Start, nodeRange.End);
        if (part.Content is not { Block: var block } || range.IsEmpty)
        {
            return;
        }

        ranges[block] = ranges.TryGetValue(block, out var other)
            ? new TextRange(Math.Min(range.Start, other.Start), Math.Max(range.End, other.End))
            : range;
    }
}
