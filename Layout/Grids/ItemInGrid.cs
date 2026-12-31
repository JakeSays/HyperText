using HyperText.Css.Properties;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

// An item together with the tracks of the grid that contains it. A subgrid and the grid around it
// can have lines in different directions.
internal readonly struct ItemInGrid
{
    private readonly GridTrackData _tracks;
    private readonly CssWritingDirection _direction;

    public GridItem Item { get; }

    public GridTrackData Tracks => _tracks;

    public ItemInGrid(GridItem item, GridTrackData tracks, CssWritingDirection direction)
    {
        Item = item;
        _tracks = tracks;
        _direction = direction;
    }

    // The tracks that run along an axis of another grid
    public GridTracks GetTracks(GridAxis axis, CssWritingDirection direction)
    {
        var gridAxis = direction.IsParallelTo(_direction)
            ? axis
            : axis.Opposite;
        return _tracks.GetTracks(gridAxis);
    }
}
