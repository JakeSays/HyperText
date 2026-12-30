using System;

namespace HyperText.Style.Selectors;

// What a pseudo-class can test about a scroll button, a scroll mark or the group of the marks
[Flags]
internal enum PartState
{
    None = 0,
    Hovered = 1 << 0,
    Active = 1 << 1,
    Focused = 1 << 2,

    // Whether the focus is there because of the keyboard.
    FocusVisible = 1 << 3,
    FocusWithin = 1 << 4,

    // Whether a button cannot scroll any further.
    Disabled = 1 << 5,

    // Whether the content around the target of a mark is visible at the moment.
    Current = 1 << 6,

    // Whether the mark is before or after that one.
    BeforeCurrent = 1 << 7,
    AfterCurrent = 1 << 8,

    // The states that show which mark is the current one
    Marks = Current | BeforeCurrent | AfterCurrent,
}
