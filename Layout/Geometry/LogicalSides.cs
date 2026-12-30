using System;

namespace HyperText.Layout.Geometry;

// A selection of the four sides of a box, relative to the direction of the text.
[Flags]
internal enum LogicalSides
{
    None = 0,
    InlineStart = 1,
    InlineEnd = 2,
    BlockStart = 4,
    BlockEnd = 8,
}
