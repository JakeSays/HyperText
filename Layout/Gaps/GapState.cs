using System;

namespace HyperText.Layout.Gaps;

// What is on both sides of a gap, between two places where other gaps cross it.
[Flags]
internal enum GapState : byte
{
    None = 0,

    // The cell before the gap is empty.
    EmptyBefore = 1,

    EmptyAfter = 2,

    Empty = EmptyBefore | EmptyAfter,

    // An item covers the gap.
    Blocked = 4,
}
