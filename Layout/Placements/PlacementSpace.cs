namespace HyperText.Layout.Placements;

// The coordinates at the current place in a page: their units, and the way from there to the page
internal readonly struct PlacementSpace
{
    public PlacementUnits Units { get; }

    // From the units of the result at this place to the page, or null if both are the same
    public PlacementMatrix? Matrix { get; }

    public PlacementSpace(PlacementUnits units, PlacementMatrix? matrix)
    {
        Units = units;
        Matrix = matrix;
    }
}
