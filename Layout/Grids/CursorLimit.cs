namespace HyperText.Layout.Grids;

// In which directions the search for a free place can move.
internal enum CursorLimit : byte
{
    None,

    // The item has to stay in its row, even if this creates more columns.
    KeepMajorLine,

    // The item has to stay in its column.
    KeepMinorLine,
}
