namespace HyperText.Layout.Tables;

// The side of a box that defines an edge between cells.
internal enum TableEdgeSide : byte
{
    Top,
    Right,
    Bottom,
    Left,

    // The edge is within a cell that spans several rows or columns, so nothing is there.
    Hidden,
}
