using System;

namespace HyperText.Style.Containers;

// Sides of the screen
[Flags]
internal enum ContainerSides
{
    None = 0,
    Top = 1 << 0,
    Right = 1 << 1,
    Bottom = 1 << 2,
    Left = 1 << 3,
}
