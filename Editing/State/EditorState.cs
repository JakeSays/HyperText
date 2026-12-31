using HyperText.Editing.Commands;

namespace HyperText.Editing.State;

/// <summary>
/// Everything that a toolbar displays. The object never changes, and each action of the user
/// creates a new one.
/// </summary>
public sealed class EditorState
{
    /// <summary>The look of the selected text.</summary>
    public TextState Text { get; }

    /// <summary>The look of the selected paragraphs.</summary>
    public ParagraphState Paragraph { get; }

    /// <summary>The selected picture, or null if something else or nothing is selected.</summary>
    public ImageState? Image { get; }

    /// <summary>The table that contains the selection, or null.</summary>
    public TableState? Table { get; }

    /// <summary>Whether a command can be reversed.</summary>
    public bool CanUndo { get; }

    /// <summary>Whether a command was reversed and can be repeated.</summary>
    public bool CanRedo { get; }

    /// <summary>Whether the message is different from the one that was loaded or saved.</summary>
    public bool IsModified { get; }

    internal EditorState(DocumentEditor editor)
    {
        Text = new TextState(editor.Session);
        Paragraph = new ParagraphState(editor.Session);
        Image = ImageState.Create(editor.Session);
        Table = TableState.Create(editor.Session);
        CanUndo = editor.History.CanUndo;
        CanRedo = editor.History.CanRedo;
        IsModified = editor.History.IsModified;
    }
}
