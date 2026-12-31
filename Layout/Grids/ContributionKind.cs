namespace HyperText.Layout.Grids;

// The steps in which the content makes tracks larger. See
// https://drafts.csswg.org/css-grid-2/#algo-spanning-items.
internal enum ContributionKind : byte
{
    // The smallest size of each item, for all tracks whose smallest size depends on the content
    IntrinsicMinimum,

    // The smallest useful width, for the tracks with "min-content" or "max-content" as their
    // smallest size
    ContentMinimum,

    // The largest useful width, for the tracks with "max-content" as their smallest size
    MaxContentMinimum,

    // The same two for the largest size of the tracks
    IntrinsicMaximum,
    MaxContentMaximum,

    // The free space of the container, which does not belong to an item
    FreeSpace,
}
