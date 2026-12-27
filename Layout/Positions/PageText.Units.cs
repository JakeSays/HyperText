using System;
using Std.Html.Dom;
using Std.Html.Layout.Text;

namespace Std.Html.Layout.Positions;

// Words and paragraphs
internal sealed partial class PageText
{
    // Whether the first position is before the second one, or equal. Unknown positions count as equal.
    public bool AreInOrder(DomPosition first, DomPosition second)
    {
        return FindPosition(first) is not { } start || FindPosition(second) is not { } end || start.CompareTo(end) <= 0;
    }

    // The word or paragraph around a position, or null if the page does not have any text there.
    public PositionRange? FindUnit(DomPosition position, TextUnit unit)
    {
        if (unit is TextUnit.Letter)
        {
            return new PositionRange(position, position);
        }

        if (FindPosition(position) is not { } place || place.Part >= _parts.Count)
        {
            return null;
        }

        var part = _parts[place.Part];
        if (part.Content is not { } content)
        {
            return part.Node.Parent is null
                ? null
                : new PositionRange(DomPosition.GetBefore(part.Node), DomPosition.GetAfter(part.Node));
        }

        var offset = part.FindRange(place.Offset, place.Offset).Start;
        var range = unit switch
        {
            TextUnit.Word => WordRules.Find(content.Text, offset),
            TextUnit.Paragraph => FindParagraph(content.Text, offset),
            TextUnit.Letter => throw new InvalidOperationException("A letter does not need a search."),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit is not defined."),
        };
        return content.Map.FindPosition(range.Start, false) is { } start && content.Map.FindPosition(range.End, true) is { } end
            ? new PositionRange(start, end)
            : null;
    }

    private static TextRange FindParagraph(string text, int offset)
    {
        const char LineBreak = '\n';
        var start = offset == 0
            ? 0
            : text.LastIndexOf(LineBreak, offset - 1) + 1;
        var end = text.IndexOf(LineBreak, offset);
        return new TextRange(start, end < 0 ? text.Length : end);
    }
}
