namespace HyperText.Editing.History;

/// <summary>
/// A history of an application, which replaces the one of an editor. This is useful if the document
/// of the editor only displays another one, for example a Markdown text.
/// </summary>
/// <remarks>
/// The keys and commands for undo and redo then call the methods of this class, which have to
/// change the document of the editor.
/// </remarks>
public abstract class HostHistory
{
    /// <summary>Whether there is a step that the user can reverse.</summary>
    public abstract bool CanUndo { get; }

    /// <summary>Whether there is a reversed step that the user can repeat.</summary>
    public abstract bool CanRedo { get; }

    /// <summary>Reverses the last step.</summary>
    public abstract void Undo();

    /// <summary>Repeats the last step that was reversed.</summary>
    public abstract void Redo();

    /// <summary>
    /// Is called after each step of the user. The document and the selection are in their new state
    /// already, and the application can change the document further.
    /// </summary>
    /// <param name="joinsPrevious">
    /// Whether the step belongs together with the one before it, for example because the user types
    /// a word. A single undo should reverse both of them.
    /// </param>
    public abstract void AddStep(bool joinsPrevious);
}
