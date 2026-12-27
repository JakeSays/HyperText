using Std.Html.Editing.History;

namespace Std.Html.Editing.Commands;

// A command that changes the content as one step of the history
internal abstract class ContentCommand : EditCommand
{
    internal sealed override bool CanExecute(MessageEditor editor)
    {
        return editor.Session.HasSelection && CanChange(editor.Session);
    }

    internal sealed override void Execute(MessageEditor editor)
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

    protected virtual bool CanChange(EditSession session)
    {
        return true;
    }

    protected virtual EditStepKind FindKind(EditSession session)
    {
        return EditStepKind.Command;
    }

    protected abstract void Change(EditSession session);
}
