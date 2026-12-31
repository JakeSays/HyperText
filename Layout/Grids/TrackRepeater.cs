using System.Collections.Immutable;

namespace HyperText.Layout.Grids;

// A part of a list of tracks: a single track, or everything in "repeat()".
internal sealed class TrackRepeater
{
    private readonly int _count;

    // The sizes in one repetition. A subgrid does not have any, because it uses the tracks of the
    // grid around it.
    public ImmutableArray<TrackSize> Sizes { get; }

    // The number of tracks in one repetition, or that of lines in a subgrid
    public int TrackCount { get; }

    public TrackRepeatKind Kind { get; }

    public bool IsAutomatic => Kind is not TrackRepeatKind.Fixed;

    public TrackRepeater(ImmutableArray<TrackSize> sizes, int trackCount, TrackRepeatKind kind = TrackRepeatKind.Fixed, int count = 1)
    {
        Sizes = sizes;
        TrackCount = trackCount;
        Kind = kind;
        _count = count;
    }

    // The argument is the number of repetitions if the available space decides about it.
    public int GetCount(int automaticCount)
    {
        return IsAutomatic
            ? automaticCount
            : _count;
    }
}
