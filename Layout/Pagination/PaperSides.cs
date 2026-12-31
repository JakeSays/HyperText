using System;

namespace HyperText.Layout.Pagination;

// The edges of the paper that a box in the margin of a page touches. A box in a corner has two of
// them.
[Flags]
internal enum PaperSides
{
    None = 0,
    Top = 1,
    Right = 2,
    Bottom = 4,
    Left = 8,
}
