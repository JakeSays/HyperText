using System;

namespace HyperText.Style.Values;

// The lines of the property "text-decoration-line".
[Flags]
internal enum StyleTextLines : byte
{
    None = 0,
    Underline = 1,
    Overline = 1 << 1,
    LineThrough = 1 << 2,
    Blink = 1 << 3,
    SpellingError = 1 << 4,
    GrammarError = 1 << 5,
}
