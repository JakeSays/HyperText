using System;

namespace HyperText.Layout.Placements;

/// <summary>The sides of a box.</summary>
[Flags]
public enum PlacementSides
{
    /// <summary>None of the sides.</summary>
    None = 0,

    /// <summary>The upper side.</summary>
    Top = 1,

    /// <summary>The right side.</summary>
    Right = 2,

    /// <summary>The lower side.</summary>
    Bottom = 4,

    /// <summary>The left side.</summary>
    Left = 8,

    /// <summary>All four sides.</summary>
    All = Top | Right | Bottom | Left,
}
