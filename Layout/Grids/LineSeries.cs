namespace HyperText.Layout.Grids;

// Lines at equal distances, for example those of "repeat(1000, [a] 10px 20px)". The style of a
// small page can define millions of lines, so a list of their numbers would need too much memory.
internal readonly struct LineSeries
{
    public int First { get; }

    // The distance between two lines, which is at least 1
    public int Step { get; }

    public int Count { get; }

    public int Last => First + (Step * (Count - 1));

    public LineSeries(int first, int step = 1, int count = 1)
    {
        First = first;
        Step = step;
        Count = count;
    }

    // The first line of the series that is not before the given one, or null
    public int? FindNext(int line)
    {
        if (line <= First)
        {
            return First;
        }

        if (line > Last)
        {
            return null;
        }

        return First + ((line - First + Step - 1) / Step * Step);
    }

    // The last line of the series that is not after the given one, or null
    public int? FindPrevious(int line)
    {
        if (line >= Last)
        {
            return Last;
        }

        if (line < First)
        {
            return null;
        }

        return First + ((line - First) / Step * Step);
    }

    public LineSeries Move(int distance)
    {
        return new LineSeries(First + distance, Step, Count);
    }

    // The part of the series between two lines, or null if it is empty
    public LineSeries? Limit(int minimum, int maximum)
    {
        return FindNext(minimum) is { } first && FindPrevious(maximum) is { } last && first <= last
            ? new LineSeries(first, Step, ((last - first) / Step) + 1)
            : null;
    }

    // The same lines if they count from the other end. The argument is the number of the last line
    // of the grid.
    public LineSeries Reverse(int lastLine)
    {
        return new LineSeries(lastLine - Last, Step, Count);
    }
}
