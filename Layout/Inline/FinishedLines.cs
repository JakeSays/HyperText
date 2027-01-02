using System;
using System.Collections.Immutable;
using HyperText.Layout.Fragments;

namespace HyperText.Layout.Inline;

// The lines from the last layout of a block. After a change of the text, most of them are still
// right.
internal sealed class FinishedLines
{
    // The place of each line in the list of the items
    private readonly ImmutableArray<int> _itemIndexes;
    private readonly BoxFragment _box;

    public InlineContent Content { get; }

    // Whether something in the lines can scroll, or gets its final place from a scroll position.
    public bool DependsOnScrolling => _box.DependsOnScrolling;

    public LineWidths Widths { get; }

    public ImmutableArray<LineStart> Starts { get; }

    private FinishedLines(InlineContent content, LineWidths widths, ImmutableArray<LineStart> starts, ImmutableArray<int> itemIndexes, BoxFragment box)
    {
        Content = content;
        Widths = widths;
        Starts = starts;
        _itemIndexes = itemIndexes;
        _box = box;
    }

    // Returns null if the box does not have exactly these lines.
    public static FinishedLines? Create(InlineContent content, LineWidths widths, ImmutableArray<LineStart> starts, BoxFragment box)
    {
        var itemIndexes = ImmutableArray.CreateBuilder<int>(starts.Length);
        for (var i = 0; i < box.OriginalLines.Length; i += box.OriginalLines[i].DescendantCount + 1)
        {
            itemIndexes.Add(i);
        }

        return itemIndexes.Count == starts.Length
            ? new FinishedLines(content, widths, starts, itemIndexes.DrainToImmutable(), box)
            : null;
    }

    public LineItem GetLine(int index)
    {
        return _box.OriginalLines[_itemIndexes[index]];
    }

    // The lines together with everything in them. The result is not a copy.
    public ReadOnlySpan<LineItem> GetItems(int firstLine, int count)
    {
        var start = _itemIndexes[firstLine];
        var end = firstLine + count < _itemIndexes.Length
            ? _itemIndexes[firstLine + count]
            : _box.OriginalLines.Length;
        return _box.OriginalLines.AsSpan(start, end - start);
    }
}
