namespace HyperText.Parsing;

// The result of reading a character reference: one or two UTF-16 units.
internal readonly struct CharacterReference
{
    // The number of characters after the ampersand that belong to the reference.
    public int Length { get; }

    public char First { get; }

    // NUL for a reference that is only one unit long. The text of a reference never contains a NUL.
    public char Second { get; }

    public CharacterReference(int length, char first, char second)
    {
        Length = length;
        First = first;
        Second = second;
    }
}
