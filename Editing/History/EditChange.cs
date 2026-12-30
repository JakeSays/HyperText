namespace HyperText.Editing.History;

// One change of a document, which can be reversed and repeated.
internal abstract class EditChange
{
    // About how much memory the change keeps, in bytes
    public abstract long Size { get; }

    // The document has to be in the state directly after the change.
    public abstract void Undo();

    // The document has to be in the state directly before the change.
    public abstract void Redo();
}
