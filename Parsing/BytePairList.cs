using System;

namespace HyperText.Parsing;

// The first interesting pairs of a text. That many are enough for a decision.
internal sealed class BytePairList
{
    private const int Capacity = 48;

    private readonly BytePair[] _pairs = new BytePair[Capacity];

    public int Count { get; private set; }

    // The number of pairs that already had an effect on the scores.
    public int ScoredCount { get; private set; }

    public bool IsFull => Count == Capacity;

    public bool HasNew => Count > ScoredCount;

    public ReadOnlySpan<BytePair> New => _pairs.AsSpan(ScoredCount, Count - ScoredCount);

    public BytePair this[int index] => _pairs[index];

    public void Add(BytePair pair)
    {
        _pairs[Count] = pair;
        Count++;
    }

    public void MarkScored()
    {
        ScoredCount = Count;
    }

    public void MoveToEvenOffset(int index)
    {
        _pairs[index] = _pairs[index].MoveToEvenOffset();
    }

    // Whether the pair comes directly after the previous one in the text.
    public bool IsConsecutive(int index)
    {
        return index > 0 && _pairs[index].Offset == _pairs[index - 1].Offset + 2;
    }
}
