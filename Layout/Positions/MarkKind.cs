namespace HyperText.Layout.Positions;

// Why a part of a page is marked. A later kind is drawn on top of an earlier one.
internal enum MarkKind : byte
{
    // The text is a result of the search.
    Match,

    // The text is the result of the search that the user looks at.
    CurrentMatch,

    // The text is a misspelled word.
    Misspelling,

    // The user has selected the text.
    Selection,

    // The text comes from an input method, and the user has not confirmed it yet.
    Composition,

    // The caret, which is not a part of the text.
    Caret,
}
