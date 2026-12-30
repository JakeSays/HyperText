using System;

namespace HyperText.Layout.Text;

// Which edges of a text are at an edge of its line, and what this means for punctuation marks
[Flags]
internal enum LineEdges : byte
{
    None = 0,

    // The text starts a line, so the characters before it do not matter.
    StartsLine = 1,

    // The first character loses the empty half of its square.
    TrimsStart = 2,

    // The last character loses the empty half of its square.
    TrimsEnd = 4,
}
