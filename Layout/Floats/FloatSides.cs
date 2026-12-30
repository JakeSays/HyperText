using System;

namespace HyperText.Layout.Floats;

// Which floating boxes a box has to stay below.
[Flags]
internal enum FloatSides
{
    None = 0,
    Left = 1,
    Right = 2,
    Both = Left | Right,
}
