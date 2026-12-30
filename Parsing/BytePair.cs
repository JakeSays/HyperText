namespace HyperText.Parsing;

// Two bytes of a text that say something about its encoding.
internal readonly struct BytePair
{
    public byte First { get; }

    public byte Second { get; }

    public int Offset { get; }

    // By how many bits the points for the pair are reduced. Text in tags counts less.
    public int WeightShift { get; }

    public BytePair(byte first, byte second, int offset, int weightShift)
    {
        First = first;
        Second = second;
        Offset = offset;
        WeightShift = weightShift;
    }

    public BytePair MoveToEvenOffset()
    {
        return new BytePair(First, Second, Offset & ~1, WeightShift);
    }
}
