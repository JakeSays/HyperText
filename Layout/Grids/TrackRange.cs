using System;

namespace HyperText.Layout.Grids;

// Tracks next to each other that belong to the same part of the list in the style. No item starts
// or ends within a range, so all tracks with the same size in the style also get the same size in
// the grid. They form a set.
internal readonly struct TrackRange : IEquatable<TrackRange>
{
    // The first of the lines
    public int Start { get; }

    public int TrackCount { get; }

    public int FirstSet { get; }

    // The number of different sizes in the style. It is zero for collapsed tracks.
    public int SetCount { get; }

    // The place in the style: the part of the list and the track in it. The part is null if the
    // tracks are just "auto".
    public int? RepeaterIndex { get; }

    public int RepeaterOffset { get; }

    public TrackTraits Traits { get; }

    public int End => Start + TrackCount;

    public int EndSet => FirstSet + SetCount;

    public bool IsCollapsed => (Traits & TrackTraits.Collapsed) is not TrackTraits.None;

    public bool IsImplicit => (Traits & TrackTraits.Implicit) is not TrackTraits.None;

    public TrackRange(int start, int trackCount, int firstSet, int setCount, int? repeaterIndex, int repeaterOffset, TrackTraits traits)
    {
        Start = start;
        TrackCount = trackCount;
        FirstSet = firstSet;
        SetCount = setCount;
        RepeaterIndex = repeaterIndex;
        RepeaterOffset = repeaterOffset;
        Traits = traits;
    }

    // The same tracks at another place, for the grid in another one
    public TrackRange Move(int start, int firstSet)
    {
        return new TrackRange(start, TrackCount, firstSet, SetCount, RepeaterIndex, RepeaterOffset, Traits);
    }

    public TrackRange SetTraits(TrackTraits traits)
    {
        return new TrackRange(Start, TrackCount, FirstSet, SetCount, RepeaterIndex, RepeaterOffset, traits);
    }

    public bool Equals(TrackRange other)
    {
        return Start == other.Start
            && TrackCount == other.TrackCount
            && FirstSet == other.FirstSet
            && SetCount == other.SetCount
            && RepeaterIndex == other.RepeaterIndex
            && RepeaterOffset == other.RepeaterOffset
            && Traits == other.Traits;
    }

    public override bool Equals(object? obj)
    {
        return obj is TrackRange other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Start, TrackCount, FirstSet, SetCount, RepeaterIndex, RepeaterOffset, Traits);
    }

    public static bool operator ==(TrackRange left, TrackRange right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(TrackRange left, TrackRange right)
    {
        return !left.Equals(right);
    }
}
