using HyperText.Dom;
using HyperText.Editing.Content;

namespace HyperText.Editing.Commands;

// Moves the selected content to another place in one step. The caret is after the content at the
// end.
internal sealed class MoveSelectionCommand : ContentCommand
{
    private readonly string _markup;
    private readonly DomPosition _target;

    internal override bool IsAllowedInPlainText => true;

    // The markup is a clean copy of the selected content.
    public MoveSelectionCommand(string markup, DomPosition target)
    {
        _markup = markup;
        _target = target;
    }

    // The content cannot move into itself.
    protected override bool CanChange(EditSession session)
    {
        var isInSelection = session.FindCells() is { } range
            ? range.Contains(_target.Node)
            : _target.CompareTo(session.Start) >= 0 && _target.CompareTo(session.End) <= 0;
        return !session.IsCollapsed
            && !isInSelection
            && NestingLevels.Count(_target.Node) + InsertContentCommand.CountLevels(session, _markup) <= session.Options.MaximumTreeDepth;
    }

    protected override void Change(EditSession session)
    {
        // The place moves along if the content before it disappears.
        using var target = session.Document.CreateRange();
        target.SetStart(_target.Node, _target.Offset);
        target.Collapse(true);
        new ContentRemover(session).RemoveSelection();
        session.Pending.Clear();
        session.SetCaret(target.Start);
        InsertContentCommand.Insert(session, _markup);
    }
}
