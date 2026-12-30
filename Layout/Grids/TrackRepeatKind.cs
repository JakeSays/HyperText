namespace HyperText.Layout.Grids;

// How often the tracks in a part of a list repeat.
internal enum TrackRepeatKind : byte
{
    Fixed,

    // As often as they fit into the grid
    AutoFill,

    // The same, but tracks that stay empty disappear.
    AutoFit,
}
