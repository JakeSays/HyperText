namespace HyperText.Editing.Carets;

// How far a key moves the caret
internal enum CaretMovement
{
    PreviousLetter,
    NextLetter,
    PreviousWord,
    NextWord,
    LineStart,
    LineEnd,
    LineUp,
    LineDown,
    PageUp,
    PageDown,
    PreviousParagraph,
    NextParagraph,
    DocumentStart,
    DocumentEnd,
}
