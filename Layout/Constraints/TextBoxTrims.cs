using System;

namespace HyperText.Layout.Constraints;

// Which lines lose the space above or below their letters because of the property "text-box-trim".
[Flags]
internal enum TextBoxTrims : byte
{
    None = 0,

    // The start of the first line in the block, and the end of the last one
    Start = 1,
    End = 1 << 1,

    // The start of the first line after a break between columns, and the end of the last one before
    // it
    ColumnStart = 1 << 2,
    ColumnEnd = 1 << 3,

    // The end of exactly this line. Everything after it is empty.
    LineEnd = 1 << 4,

    // The end of the last line within the limit of "-webkit-line-clamp"
    LimitEnd = 1 << 5,
}
