using System;

namespace HyperText.Layout.Scrolling;

// The scroll bars of a box
[Flags]
internal enum Scrollbars : byte
{
    None = 0,

    // At the bottom of the box
    Horizontal = 1,

    // At the right side of the box, or at the left side if the text runs from the right to the left
    Vertical = 2,

    Both = Horizontal | Vertical,
}
