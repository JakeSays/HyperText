namespace HyperText.Ui.Common.Input;

/// <summary>The purpose of a shortcut that all programs of an operating system share.</summary>
public enum ShortcutKind
{
    /// <summary>Copies the selection.</summary>
    Copy,

    /// <summary>Moves the selection to the clipboard.</summary>
    Cut,

    /// <summary>Inserts the content of the clipboard.</summary>
    Paste,

    /// <summary>Reverses the last change.</summary>
    Undo,

    /// <summary>Repeats the change that the user has reversed last.</summary>
    Redo,

    /// <summary>Selects everything.</summary>
    SelectAll,

    /// <summary>Moves the caret to the start of the line.</summary>
    LineStart,

    /// <summary>Moves the caret to the end of the line.</summary>
    LineEnd,

    /// <summary>Moves the caret to the start of the document.</summary>
    DocumentStart,

    /// <summary>Moves the caret to the end of the document.</summary>
    DocumentEnd,

    /// <summary>Extends the selection to the start of the line.</summary>
    LineStartWithSelection,

    /// <summary>Extends the selection to the end of the line.</summary>
    LineEndWithSelection,

    /// <summary>Extends the selection to the start of the document.</summary>
    DocumentStartWithSelection,

    /// <summary>Extends the selection to the end of the document.</summary>
    DocumentEndWithSelection,
}
