using HyperText.Editing.History;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Commands;

// Deletes the selection, or else what is before or after the caret.
internal sealed class DeleteCommand : ContentCommand
{
    private readonly bool _isForward;
    private readonly TextUnit _unit;

    internal override bool IsAllowedInPlainText => true;

    public DeleteCommand(bool isForward, TextUnit unit)
    {
        _isForward = isForward;
        _unit = unit;
    }

    protected override EditStepKind FindKind(EditSession session)
    {
        if (!session.IsCollapsed || _unit is not TextUnit.Letter)
        {
            return EditStepKind.Command;
        }

        return _isForward
            ? EditStepKind.DeletingForward
            : EditStepKind.DeletingBackward;
    }

    protected override void Change(EditSession session)
    {
        var remover = new ContentRemover(session);
        if (!session.IsCollapsed)
        {
            remover.RemoveSelection();
        }
        else if (_isForward)
        {
            remover.RemoveForward(_unit);
        }
        else
        {
            remover.RemoveBackward(_unit);
        }
    }
}
