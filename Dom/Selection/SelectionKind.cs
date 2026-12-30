namespace HyperText.Dom.Selection;

/// <summary>What is selected in a document.</summary>
public enum SelectionKind
{
    /// <summary>Nothing. The cursor is missing too.</summary>
    None,

    /// <summary>Only a place, where the cursor is.</summary>
    Caret,

    /// <summary>A part of the document.</summary>
    Range,
}
