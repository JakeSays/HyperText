namespace HyperText.Layout.Grids;

// How a property such as "grid-row-start" describes the edge of an item.
internal enum GridLineKind : byte
{
    // The word "auto"
    Automatic,

    // A number of tracks, or of lines with a name, from the opposite edge
    Span,

    // The number of a line, or of a line with a name
    Line,

    // The name alone. It can be that of an area or that of a line.
    Name,
}
