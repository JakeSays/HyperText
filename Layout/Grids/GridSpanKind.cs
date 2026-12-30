namespace HyperText.Layout.Grids;

// What the numbers of a span stand for.
internal enum GridSpanKind : byte
{
    // Only the number of tracks is known. The grid chooses the place.
    Automatic,

    // The numbers count from the first track of the style, so tracks before it have negative ones.
    Relative,

    // The numbers count from the first track of the whole grid.
    Final,
}
