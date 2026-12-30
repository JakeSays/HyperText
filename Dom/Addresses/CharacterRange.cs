namespace HyperText.Dom.Addresses;

// Some neighboring characters that have the same value in a table of DomainCharacters.
internal readonly struct CharacterRange
{
    public int First { get; }

    public int Last { get; }

    public char Kind { get; }

    public string Value { get; }

    public CharacterRange(int first, int last, char kind, string value)
    {
        First = first;
        Last = last;
        Kind = kind;
        Value = value;
    }
}
