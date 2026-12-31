using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Layout.Grids;

// The tracks in the property "grid-template-columns" or "grid-template-rows", together with the
// names of the lines between them.
internal sealed class TrackList
{
    public static readonly TrackList Empty = new([], false, 0, 0, NamedLines.Empty, NamedLines.Empty, 0);

    public ImmutableArray<TrackRepeater> Repeaters { get; }

    // Whether the grid uses the tracks of the grid around it.
    public bool IsSubgrid { get; }

    // The part of the list whose repetitions depend on the available space, or null
    public TrackRepeater? AutomaticRepeater { get; }

    // The number of tracks in all other parts
    public int FixedTrackCount { get; }

    // The number of lines in all other parts. Only the list of a subgrid needs it.
    public int FixedLineCount { get; }

    // The names of the lines. The automatic part counts as a single track here, because the number
    // of its repetitions is not known yet.
    public NamedLines Names { get; }

    // The names within one repetition of the automatic part. The first line there has the number
    // zero.
    public NamedLines RepeatedNames { get; }

    // The line where the automatic part starts
    public int AutomaticStart { get; }

    public TrackList(
        ImmutableArray<TrackRepeater> repeaters,
        bool isSubgrid,
        int fixedTrackCount,
        int fixedLineCount,
        NamedLines names,
        NamedLines repeatedNames,
        int automaticStart)
    {
        Repeaters = repeaters;
        IsSubgrid = isSubgrid;
        FixedTrackCount = fixedTrackCount;
        FixedLineCount = fixedLineCount;
        Names = names;
        RepeatedNames = repeatedNames;
        AutomaticStart = automaticStart;
        AutomaticRepeater = FindAutomaticRepeater(repeaters);
    }

    public static TrackList Create(CssValue value)
    {
        return value is CssListValue list
            ? new TrackListBuilder(list).Build()
            : Empty;
    }

    // The sizes of the tracks that a grid creates for more content.
    public static TrackRepeater CreateAutomatic(CssValue value)
    {
        var sizes = new List<TrackSize>();
        if (value is CssListValue list)
        {
            foreach (var size in list.Values)
            {
                sizes.Add(TrackSize.Create(size));
            }
        }
        else
        {
            sizes.Add(TrackSize.Create(value));
        }

        return new TrackRepeater([.. sizes], sizes.Count);
    }

    private static TrackRepeater? FindAutomaticRepeater(ImmutableArray<TrackRepeater> repeaters)
    {
        foreach (var repeater in repeaters)
        {
            if (repeater.IsAutomatic)
            {
                return repeater;
            }
        }

        return null;
    }
}
