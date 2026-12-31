using System;

namespace HyperText.Layout.Styles;

// In which ways the content of an element is independent of everything around it
[Flags]
internal enum Containment
{
    None = 0,

    // The content does not count for the width.
    InlineSize = 1 << 0,

    // The content does not count for the height.
    BlockSize = 1 << 1,
    Size = InlineSize | BlockSize,

    // Nothing from outside can be between the content, and all absolute boxes relate to the
    // element.
    Layout = 1 << 2,

    // The content is not visible outside of the element.
    Paint = 1 << 3,

    // Counters and quotation marks start again.
    Style = 1 << 4,
    Content = Layout | Paint | Style,
    Strict = Content | Size,
}
