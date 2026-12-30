using System;

namespace HyperText.Layout.Grids;

// What is special about some tracks, or about the tracks that an item covers.
[Flags]
internal enum TrackTraits
{
    None = 0,

    // The smallest size is "auto".
    AutomaticMinimum = 1,

    FixedMinimum = 2,

    FixedMaximum = 4,

    // The size is a share of the free space, such as "2fr".
    Flexible = 8,

    // The size depends on the content.
    Intrinsic = 16,

    // The size is not the same in every case.
    Indefinite = 32,

    DependsOnAvailableSize = 64,

    // The tracks do not have a size, because nothing is in them.
    Collapsed = 128,

    // The tracks are not in the style.
    Implicit = 256,
}
