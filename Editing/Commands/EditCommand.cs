namespace HyperText.Editing.Commands;

/// <summary>
/// Something that a user can do with a message. The class <see cref="EditCommands"/> creates all
/// commands.
/// </summary>
public abstract class EditCommand
{
    // Whether the command is also available while the message only consists of plain text.
    internal virtual bool IsAllowedInPlainText => false;

    private protected EditCommand()
    {
    }

    internal abstract bool CanExecute(DocumentEditor editor);

    internal abstract void Execute(DocumentEditor editor);
}
