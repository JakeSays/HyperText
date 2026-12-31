using System;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

// The baselines that the items in each set of tracks share. Items of the major group count from the
// start of their first track, and those of the minor group from the end of their last one. A set
// that lacks such items has the smallest number.
internal sealed class TrackBaselines : IEquatable<TrackBaselines>
{
    private readonly LayoutUnit[] _major;
    private readonly LayoutUnit[] _minor;

    public TrackBaselines(int setCount)
    {
        _major = new LayoutUnit[setCount];
        _minor = new LayoutUnit[setCount];
        Array.Fill(_major, LayoutUnit.Minimum);
        Array.Fill(_minor, LayoutUnit.Minimum);
    }

    private TrackBaselines(TrackBaselines source)
    {
        _major = [.. source._major];
        _minor = [.. source._minor];
    }

    public TrackBaselines Copy()
    {
        return new TrackBaselines(this);
    }

    public LayoutUnit GetBaseline(int set, bool isMajor)
    {
        var baselines = isMajor
            ? _major
            : _minor;
        return set < baselines.Length
            ? baselines[set]
            : LayoutUnit.Minimum;
    }

    // The largest baseline of all items counts.
    public void Add(int set, bool isMajor, LayoutUnit baseline)
    {
        var baselines = isMajor
            ? _major
            : _minor;
        baselines[set] = LayoutUnit.Max(baselines[set], baseline);
    }

    // Copies the baselines of a set, with a distance from the edge for each group.
    public void Copy(
        TrackBaselines source,
        int sourceSet,
        int set,
        LayoutUnit majorDistance,
        LayoutUnit minorDistance,
        bool exchangesGroups)
    {
        var major = Move(source._major[sourceSet], majorDistance);
        var minor = Move(source._minor[sourceSet], minorDistance);
        _major[set] = exchangesGroups
            ? minor
            : major;
        _minor[set] = exchangesGroups
            ? major
            : minor;

        static LayoutUnit Move(LayoutUnit baseline, LayoutUnit distance)
        {
            return baseline == LayoutUnit.Minimum
                ? baseline
                : baseline - distance;
        }
    }

    public bool Equals(TrackBaselines? other)
    {
        return other is not null
            && _major.AsSpan().SequenceEqual(other._major)
            && _minor.AsSpan().SequenceEqual(other._minor);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as TrackBaselines);
    }

    public override int GetHashCode()
    {
        return _major.Length;
    }
}
