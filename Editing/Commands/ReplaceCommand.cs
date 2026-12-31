using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Content;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Commands;

// Exchanges the texts at some places in one step. Each new text looks like the first character of
// the old one.
internal sealed class ReplaceCommand : ContentCommand
{
    private const char Space = ' ';
    private const char NoBreakSpace = '\u00A0';

    private readonly List<PositionRange> _places;
    private readonly string _text;
    private readonly bool _keepsSelection;

    internal override bool IsAllowedInPlainText => true;

    // The places are in the order of the document. If the selection does not stay, the caret is
    // after the first new text at the end.
    public ReplaceCommand(List<PositionRange> places, string text, bool keepsSelection)
    {
        _places = places;
        _text = text.ReplaceLineEndings(Space.ToString());
        _keepsSelection = keepsSelection;
    }

    protected override bool CanChange(EditSession session)
    {
        return _places.Count > 0
            && _places.TrueForAll(place => session.Root.Contains(place.Start.Node) && session.Root.Contains(place.End.Node));
    }

    protected override void Change(EditSession session)
    {
        var selection = _keepsSelection
            ? new SelectionHolder(session)
            : null;

        // A change moves the places behind it, so all of them have to follow the document.
        var ranges = _places.ConvertAll(place =>
        {
            var range = session.Document.CreateRange();
            range.SetEnd(place.End.Node, place.End.Offset);
            range.SetStart(place.Start.Node, place.Start.Offset);
            return range;
        });
        for (var i = ranges.Count; i >= 1; i--)
        {
            Replace(session, ranges[i - 1]);
            session.Pending.Clear();
        }

        ranges.ForEach(static range => range.Dispose());
        selection?.Restore();
    }

    private void Replace(EditSession session, DomRange range)
    {
        var start = range.Start;
        if (start == range.End)
        {
            return;
        }

        var remover = new ContentRemover(session);
        if (_text.Length == 0 || start.Node is not Text text)
        {
            session.Select(start, range.End);
            remover.RemoveSelection();
            if (_text.Length > 0)
            {
                new TextInserter(session).Insert(_text);
            }

            return;
        }

        // The new text comes first, so that its element never becomes empty. The spaces must not
        // disappear while the lines are incomplete.
        var usedText = session.Tree.CollapsesSpaces(text)
            ? _text.Replace(Space, NoBreakSpace)
            : _text;
        text.InsertText(start.Offset, usedText);
        session.Select(new DomPosition(text, start.Offset + usedText.Length), range.End);
        remover.RemoveSelection();
        new TextInserter(session).Complete(session.Start, usedText.Length);
    }
}
