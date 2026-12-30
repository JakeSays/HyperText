using System.Collections.Generic;

namespace HyperText.Layout.Grids;

// All lines of a grid that have the same name.
internal sealed class LineSet
{
    private readonly List<LineSeries> _series = [];

    public bool IsEmpty => _series.Count == 0;

    public List<LineSeries> Series => _series;

    public void Add(LineSeries series)
    {
        _series.Add(series);
    }

    public void Add(LineSet other)
    {
        _series.AddRange(other._series);
    }

    // Adds the lines between the two limits after moving them by a distance.
    public void Add(LineSet other, int minimum, int maximum, int distance)
    {
        foreach (var series in other._series)
        {
            if (series.Limit(minimum, maximum) is { } part)
            {
                _series.Add(part.Move(distance));
            }
        }
    }

    // The first line that is not before the given one, or null
    public int? FindNext(int line)
    {
        int? result = null;
        foreach (var series in _series)
        {
            if (series.FindNext(line) is { } next && !(result <= next))
            {
                result = next;
            }
        }

        return result;
    }

    // The last line that is not after the given one, or null
    public int? FindPrevious(int line)
    {
        int? result = null;
        foreach (var series in _series)
        {
            if (series.FindPrevious(line) is { } previous && !(result >= previous))
            {
                result = previous;
            }
        }

        return result;
    }
}
