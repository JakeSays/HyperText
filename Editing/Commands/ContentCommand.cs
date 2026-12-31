using HyperText.Editing.Content;
using HyperText.Editing.History;

namespace HyperText.Editing.Commands;

// A command that changes the content as one step of the history
internal abstract class ContentCommand : EditCommand
{
    internal sealed override bool CanExecute(DocumentEditor editor)
    {
        var session = editor.Session;
        return session.HasSelection && HasRoom(session) && CanChange(session);
    }

    internal sealed override void Execute(DocumentEditor editor)
    {
        var session = editor.Session;
        editor.History.Run(FindKind(session), () =>
        {
            var isBackward = session.IsBackward;
            Change(session);
            session.ProtectFirstLines();

            // The user continues to move the same end of the selection.
            if (isBackward && !session.IsCollapsed && !session.IsBackward)
            {
                session.Select(session.End, session.Start);
            }
        });
    }

    // How many elements the command can add around the selected content at most, for example a list
    // and its item.
    internal virtual int CountAddedLevels(EditSession session)
    {
        return 0;
    }

    protected virtual bool CanChange(EditSession session)
    {
        return true;
    }

    protected virtual EditStepKind FindKind(EditSession session)
    {
        return EditStepKind.Command;
    }

    protected abstract void Change(EditSession session);

    // Whether the parser would keep the structure of the result. Usually, not even the deepest
    // place of the message is close to the limit.
    private bool HasRoom(EditSession session)
    {
        var maximum = session.Options.MaximumTreeDepth - CountAddedLevels(session);
        return maximum == session.Options.MaximumTreeDepth
            || session.Tree.Depth <= maximum
            || NestingLevels.FindDeepestSelected(session) <= maximum;
    }
}
