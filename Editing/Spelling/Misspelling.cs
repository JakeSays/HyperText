using HyperText.Dom;

namespace HyperText.Editing.Spelling;

// A misspelled word in a message. The positions are only valid until the next change.
internal sealed class Misspelling
{
    public string Word { get; }

    public DomPosition Start { get; }

    public DomPosition End { get; }

    public Misspelling(string word, DomPosition start, DomPosition end)
    {
        Word = word;
        Start = start;
        End = end;
    }

    // Whether a position is in the word or directly beside it.
    public bool Touches(DomPosition position)
    {
        return Start.CompareTo(position) <= 0 && End.CompareTo(position) >= 0;
    }
}
