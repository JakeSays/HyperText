using System;

namespace HyperText.Layout.Constraints;

// Things that precede a box while the position of that box is not known yet, because its margins
// can still grow. When the position turns out to be another one, these things have to move too.
[Flags]
internal enum AdjoiningObjects : byte
{
    None = 0,
    LeftFloat = 1,
    RightFloat = 2,
    Floats = LeftFloat | RightFloat,

    // An absolute box that would be a part of a line.
    InlineAbsolute = 4,
}
