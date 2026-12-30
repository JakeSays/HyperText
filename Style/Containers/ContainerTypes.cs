using System;

namespace HyperText.Style.Containers;

// The value of the property "container-type": what an element allows others to test
[Flags]
internal enum ContainerTypes
{
    None = 0,
    InlineSize = 1 << 0,
    BlockSize = 1 << 1,
    ScrollState = 1 << 2,
    Anchored = 1 << 3,
}
