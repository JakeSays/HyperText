namespace HyperText.Layout.Grids;

// The area of an item that already has its place, while the grid looks for the places of the others
internal sealed class PlacedArea
{
    public GridPosition Start { get; }

    public GridPosition End { get; }

    // The first position after which nothing can overlap the area anymore
    public GridPosition LastOverlap => new(End.MajorLine - 1, End.MinorLine);

    public PlacedArea(GridArea area, GridAxis majorAxis)
    {
        var major = area.GetSpan(majorAxis);
        var minor = area.GetSpan(majorAxis.Opposite);
        Start = new GridPosition(major.Start, minor.Start);
        End = new GridPosition(major.End, minor.End);
    }
}
