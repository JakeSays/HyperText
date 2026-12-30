namespace HyperText.Layout.Grids;

// What the sizes of the tracks are for.
internal enum SizingConstraint : byte
{
    // The final layout, or the search for the height
    Layout,

    // The smallest useful width of the whole grid
    MinContent,

    // The largest useful width
    MaxContent,
}
