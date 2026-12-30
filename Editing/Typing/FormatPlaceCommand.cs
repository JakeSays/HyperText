using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Typing;

// Changes the look of a text before the caret. The caret stays where it is.
internal sealed class FormatPlaceCommand : ContentCommand
{
    private readonly PositionRange _place;
    private readonly CharacterFormat _format;
    private readonly string _value;

    public FormatPlaceCommand(PositionRange place, CharacterFormat format, string value)
    {
        _place = place;
        _format = format;
        _value = value;
    }

    internal override int CountAddedLevels(EditSession session)
    {
        return 1;
    }

    protected override void Change(EditSession session)
    {
        // The preparation of the paragraph can remove spaces in front of the place.
        using var range = session.Document.CreateRange();
        range.SetEnd(_place.End.Node, _place.End.Offset);
        range.SetStart(_place.Start.Node, _place.Start.Offset);
        var paragraph = session.PrepareParagraph(out var index);
        if (session.Paragraphs.FindVisible(range.End)?.IsSame(paragraph) is not true)
        {
            // The user has already started a new line.
            var selection = new SelectionHolder(session);
            session.Select(range.Start, range.End);
            new FormatEditor(session).Apply(_format, _value);
            selection.Restore();
            return;
        }

        var distance = index - paragraph.FindIndex(range.End);
        session.Select(range.Start, range.End);
        new FormatEditor(session).Apply(_format, _value);

        var end = session.End;
        paragraph = session.Paragraphs.FindVisible(end)!;
        session.SetCaret(paragraph.FindPosition(paragraph.FindIndex(end) + distance));
    }
}
