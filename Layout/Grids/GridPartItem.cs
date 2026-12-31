using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

// The place and the size of an item of a grid as if pages did not exist. The layout of the pages
// needs them.
internal readonly struct GridPartItem
{
    // The size of the area, for percentages in the distance of "position: relative"
    public LogicalSize AreaSize { get; }

    public bool HasPercentageDescendant { get; }

    public GridPartItem(LogicalSize areaSize, bool hasPercentageDescendant)
    {
        AreaSize = areaSize;
        HasPercentageDescendant = hasPercentageDescendant;
    }
}
