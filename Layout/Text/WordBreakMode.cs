namespace HyperText.Layout.Text;

// Where a line can end within a text. This results from the properties "word-break", "line-break"
// and "overflow-wrap".
internal enum WordBreakMode : byte
{
    // After spaces, hyphens and the like, and between ideographs
    Normal,

    // Also between letters
    BreakAll,

    // Not between ideographs
    KeepAll,

    // In Japanese text only between phrases, and as usual in all other languages
    Phrase,

    // After every character
    BreakCharacter,
}
