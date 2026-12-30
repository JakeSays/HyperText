namespace HyperText.Layout.Grids;

// When the grid collects the baselines of its items.
internal enum BaselinePhase : byte
{
    // Before the sizes of the tracks are known
    TrackSizes,

    // Afterward, for the subgrids that were not ready before
    MissingSubgrids,

    // At the end, for the places of the items
    Final,
}
