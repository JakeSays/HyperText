using System;

namespace HyperText.Css.Math;

// What a calculation can contain in addition to numbers and lengths. That depends on the property.
[Flags]
internal enum CssMathOptions : byte
{
    None = 0,

    Percentage = 1,

    // The functions "anchor()" and "anchor-size()".
    Anchor = 1 << 1,
    AnchorSize = 1 << 2,

    // The function "calc-size()", and which words it can start with.
    ContentSize = 1 << 3,
    AutoSize = 1 << 4,
    FlexBasisSize = 1 << 5,

    // Percentages relate to the free space beside an image. It is negative if the image is larger
    // than its area.
    FreeSpace = 1 << 6,
}
