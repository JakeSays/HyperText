using System;
using System.Collections.Immutable;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

// The finished sizes of a grid and of all subgrids in it. A subgrid gets its part together with the
// space for it, because only the outermost grid can find the sizes.
internal sealed class GridSubtree : IEquatable<GridSubtree>
{
    public GridTrackData Tracks { get; }

    public GridPlacement Placement { get; }

    // The subgrids in the order of the items
    public ImmutableArray<GridSubtree> Subgrids { get; }

    // Whether a size is not known yet, here or in one of the subgrids.
    public bool HasIndefiniteSet { get; }

    public GridSubtree(GridTrackData tracks, GridPlacement placement, ImmutableArray<GridSubtree> subgrids)
    {
        Tracks = tracks;
        Placement = placement;
        Subgrids = subgrids;
        HasIndefiniteSet = tracks.HasIndefiniteSet;
        foreach (var subgrid in subgrids)
        {
            HasIndefiniteSet |= subgrid.HasIndefiniteSet;
        }
    }

    // The same grid after a break on paper changed the size of a row. As in Chromium, the subgrids
    // do not notice this.
    public GridSubtree MoveRows(int firstSet, LayoutUnit distance, bool isSingleSet = false)
    {
        var tracks = Tracks.Copy();
        tracks.SetTracks(tracks.GetTracks(GridAxis.Rows).Move(firstSet, distance, isSingleSet));
        return new GridSubtree(tracks, Placement, Subgrids);
    }

    public bool Equals(GridSubtree? other)
    {
        return other == this
            || (other is not null
                && Tracks.Equals(other.Tracks)
                && Placement.Equals(other.Placement)
                && Subgrids.AsSpan().SequenceEqual(other.Subgrids.AsSpan()));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as GridSubtree);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Tracks, Placement, Subgrids.Length);
    }
}
