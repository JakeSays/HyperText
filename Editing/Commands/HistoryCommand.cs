namespace HyperText.Editing.Commands;

// Reverses the last step, or repeats the last one that was reversed.
internal sealed class HistoryCommand : EditCommand
{
    private readonly bool _isRedo;

    internal override bool IsAllowedInPlainText => true;

    public HistoryCommand(bool isRedo)
    {
        _isRedo = isRedo;
    }

    internal override bool CanExecute(DocumentEditor editor)
    {
        return _isRedo
            ? editor.History.CanRedo
            : editor.History.CanUndo;
    }

    internal override void Execute(DocumentEditor editor)
    {
        editor.Session.Pending.Clear();
        if (_isRedo)
        {
            editor.History.Redo();
        }
        else
        {
            editor.History.Undo();
        }
    }
}
