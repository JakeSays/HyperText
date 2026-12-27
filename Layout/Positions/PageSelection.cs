using System;
using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Dom;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Inline;

namespace Std.Html.Layout.Positions;

// The part of a page between two positions, in terms of the layout
internal sealed class PageSelection
{
    public PageText Text { get; }

    public PageTextPosition Start { get; }

    public PageTextPosition End { get; }

    public PageSelection(PageText text, PageTextPosition start, PageTextPosition end)
    {
        Text = text;
        Start = start;
        End = end;
    }

    // The order of the two positions does not matter. The result is null if one of them is not on the page.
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

    // The same selection without empty texts at its ends, or null if it is empty. Within a line, the end of a text and the start
    // of the next one are the same place.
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
            ? new PageSelection(Text, start, end)
            : null;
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

    // Marks everything between the two positions, apart from what the style excludes.
    public void AddTo(PageMarks marks, MarkKind kind = MarkKind.Selection)
    {
        var ranges = new Dictionary<LayoutBlock, TextRange>();
        for (var i = Start.Part; i < Text.Parts.Count && i <= End.Part; i++)
        {
            var part = Text.Parts[i];
            var nodeRange = FindNodeRange(i);
            if (nodeRange.IsEmpty || part.Box.Style.User.UserSelect is CssValueKeyword.None)
            {
                continue;
            }

            if (part.Box is LayoutReplaced image)
            {
                marks.AddImage(image);
            }

            var range = part.FindRange(nodeRange.Start, nodeRange.End);
            if (part.Content is not { Block: var block } || range.IsEmpty)
            {
                continue;
            }

            ranges[block] = ranges.TryGetValue(block, out var other)
                ? new TextRange(Math.Min(range.Start, other.Start), Math.Max(range.End, other.End))
                : range;
        }

        foreach (var (block, range) in ranges)
        {
            marks.Add(block, range, kind);
        }
    }
}
