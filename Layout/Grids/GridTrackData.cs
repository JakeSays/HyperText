using System;

namespace HyperText.Layout.Grids;

// The columns and rows of a grid, together with the baselines of the items in them.
internal sealed class GridTrackData : IEquatable<GridTrackData>
{
    private GridTracks? _columns;
    private GridTracks? _rows;
    private TrackBaselines? _columnBaselines;
    private TrackBaselines? _rowBaselines;

    // Whether the size of a track is not known yet.
    public bool HasIndefiniteSet => _columns is { HasIndefiniteSet: true } || _rows is { HasIndefiniteSet: true };

    public bool HasBaselines => _columnBaselines is not null || _rowBaselines is not null;

    public GridTracks GetTracks(GridAxis axis)
    {
        return FindTracks(axis) ?? throw new InvalidOperationException("The tracks do not exist yet.");
    }

    // The tracks whose size this grid defines. The result is null for those of a grid around it.
    public GridSizingTracks? FindSizingTracks(GridAxis axis)
    {
        return FindTracks(axis) as GridSizingTracks;
    }

    // Whether this is a subgrid whose tracks belong to it in one of the two directions only.
    public bool HasOwnTracksOnlyIn(GridAxis axis)
    {
        return FindSizingTracks(axis) is not null && FindTracks(axis.Opposite) is { } others and not GridSizingTracks;
    }

    public void SetTracks(GridTracks tracks)
    {
        if (tracks.Axis is GridAxis.Columns)
        {
            _columns = tracks;
        }
        else
        {
            _rows = tracks;
        }
    }

    public TrackBaselines? FindBaselines(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columnBaselines
            : _rowBaselines;
    }

    public void SetBaselines(GridAxis axis, TrackBaselines baselines)
    {
        if (axis is GridAxis.Columns)
        {
            _columnBaselines = baselines;
        }
        else
        {
            _rowBaselines = baselines;
        }
    }

    // A copy that does not change when the grid goes on looking for its sizes
    public GridTrackData Copy()
    {
        var copy = new GridTrackData
        {
            _columns = _columns?.Copy(),
            _rows = _rows?.Copy(),
            _columnBaselines = _columnBaselines?.Copy(),
            _rowBaselines = _rowBaselines?.Copy(),
        };
        return copy;
    }

    public bool Equals(GridTrackData? other)
    {
        return other is not null
            && Equals(_columns, other._columns)
            && Equals(_rows, other._rows)
            && Equals(_columnBaselines, other._columnBaselines)
            && Equals(_rowBaselines, other._rowBaselines);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as GridTrackData);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_columns, _rows);
    }

    private GridTracks? FindTracks(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columns
            : _rows;
    }
}
