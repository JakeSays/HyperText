namespace HyperText.Layout.Lists;

// The numbers from the first to the last one, with both of them.
internal readonly struct CounterRange
{
    public int First { get; }

    public int Last { get; }

    public CounterRange(int first, int last)
    {
        First = first;
        Last = last;
    }

    public bool Contains(int number)
    {
        return number >= First && number <= Last;
    }
}
