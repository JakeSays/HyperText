using System;

namespace HyperText.Css.Colors;

// The parts of a color. The word "none" in the source makes a part missing.
[Flags]
internal enum CssColorParts : byte
{
    None = 0,
    First = 1,
    Second = 2,
    Third = 4,
    Alpha = 8,

    Channels = First | Second | Third,
}
