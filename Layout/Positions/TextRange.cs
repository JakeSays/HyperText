namespace HyperText.Layout.Positions;

/// <summary>Some characters in a text. The places are in UTF-16 units.</summary>
public readonly struct TextRange
{
    /// <summary>The place of the first character.</summary>
    public int Start { get; }

    /// <summary>The place after the last character.</summary>
    public int End { get; }

    /// <summary>The number of characters.</summary>
    public int Length => End - Start;

    /// <summary>Whether the range does not contain any characters.</summary>
    public bool IsEmpty => End <= Start;

    /// <summary>Creates a range.</summary>
    /// <param name="start">The place of the first character.</param>
    /// <param name="end">The place after the last character.</param>
    public TextRange(int start, int end)
    {
        Start = start;
        End = end;
    }
}
