using System;

namespace HyperText.Layout.Geometry;

// The sides that belong to a part of a box. An inline element in several lines only has its left
// side in one of them.
[Flags]
internal enum BoxSides : byte
{
    None = 0,
    Top = 1,
    Right = 2,
    Bottom = 4,
    Left = 8,
    All = Top | Right | Bottom | Left,
}
