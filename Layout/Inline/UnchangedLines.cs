using System.Collections.Immutable;
using HyperText.Css;

namespace HyperText.Layout.Inline;

// Finds the lines of the last layout that a change of the text has not affected. In a long text,
// this saves nearly the whole layout.
internal sealed class UnchangedLines
{
    // Whether a line can end at a place depends on the characters beside this place.
    private const int CharactersBesideBreak = 2;

    private readonly FinishedLines _lines;
    private readonly InlineContent _content;
    private readonly ContentChange _change;

    // The number of lines before the change that are still right
    private readonly int _countBeforeChange;

    // The first line that starts after the change
    private readonly int _firstAfterChange;

    // Whether the text after the change is still in the same elements, or null as long as nobody
    // needs to know.
    private bool? _hasSameElements;

    private UnchangedLines(FinishedLines lines, InlineContent content)
    {
        _lines = lines;
        _content = content;
        _change = ContentChange.Find(lines.Content, content);
        var starts = lines.Starts;

        // The first word of the next line decides about the end of a line. This line therefore has
        // to be the same, too.
        var firstChangedLine = FindFirstLine(starts, _change.Start - CharactersBesideBreak + 1);
        _countBeforeChange = int.Max(firstChangedLine - 2, 0);
        _firstAfterChange = FindFirstLine(starts, _change.OldEnd + CharactersBesideBreak);
    }

    // Returns null if the earlier lines have another width or direction, or if there are not any.
    // In balanced text, a change also affects the lines before.
    public static UnchangedLines? Create(InlineContent content, LineWidths widths)
    {
        if (content.FinishedLines is not { } lines
            || !lines.Widths.Equals(widths)
            || lines.Content.Block.Style != content.Block.Style
            || lines.Content.IsRightToLeft != content.IsRightToLeft
            || content.HasPlainTextDirection
            || content.Block.Style.Text.TextWrapStyle is CssValueKeyword.Balance or CssValueKeyword.Pretty
            || content.Block.Style.Text.WritingMode is not CssValueKeyword.HorizontalTb)
        {
            return null;
        }

        return new UnchangedLines(lines, content);
    }

    // Returns the lines from this place on that are still right, or null if the next line is
    // another one.
    public LineGroup? Find(LineContinuation start)
    {
        var line = FindFirstLine(_lines.Starts, start.Position.Text);
        if (FindCount(line, _countBeforeChange, start, 0, 0) is > 0 and var count)
        {
            return new LineGroup(_lines, line, count, 0, 0);
        }

        line = int.Max(FindFirstLine(_lines.Starts, start.Position.Text - _change.TextDistance), _firstAfterChange);
        count = FindCount(line, _lines.Starts.Length, start, _change.ItemDistance, _change.TextDistance);
        return count > 0 && (_hasSameElements ??= HasSameElements(_lines.Starts[line]))
            ? new LineGroup(_lines, line, count, _change.ItemDistance, _change.TextDistance)
            : null;
    }

    // Counts independent lines from the given one up to the end, if the given one starts at the
    // right place.
    private int FindCount(int line, int end, LineContinuation start, int itemDistance, int textDistance)
    {
        // The first line of a block depends on the margins before it.
        if (line == 0 || line >= end || !_lines.Starts[line].Move(itemDistance, textDistance).IsEqual(start))
        {
            return 0;
        }

        var count = 0;
        while (line + count < end && _lines.Starts[line + count].IsIndependent)
        {
            count++;
        }

        return count;
    }

    // The first line that starts at or after a character, or the number of lines
    private static int FindFirstLine(ImmutableArray<LineStart> starts, int character)
    {
        var low = 0;
        var high = starts.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (starts[middle].Position.Text >= character)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return low;
    }

    private bool HasSameElements(LineStart start)
    {
        var oldTags = _lines.Content.FindOpenTags(start.Position.Item);
        var newTags = _content.FindOpenTags(start.Position.Item + _change.ItemDistance);
        if (oldTags.Count != newTags.Count)
        {
            return false;
        }

        for (var i = 0; i < oldTags.Count; i++)
        {
            // The same element can need a box now that it did not need before, for example around a
            // block.
            if (oldTags[i].Node != newTags[i].Node || oldTags[i].NeedsFragment != newTags[i].NeedsFragment)
            {
                return false;
            }
        }

        return true;
    }
}
