namespace HyperText.Parsing;

/// <summary>
/// The text that a character reference such as <c>&amp;eacute;</c> stands for. It consists of one
/// or two UTF-16 units.
/// </summary>
public readonly struct CharacterReference
{
    /// <summary>
    /// The number of characters after the ampersand that belong to the reference.
    /// </summary>
    public int Length { get; }

    /// <summary>The first unit of the text.</summary>
    public char First { get; }

    /// <summary>
    /// The second unit of the text, or U+0000 if the text only has one. No reference stands for a
    /// text with this character.
    /// </summary>
    public char Second { get; }

    internal CharacterReference(int length, char first, char second)
    {
        Length = length;
        First = first;
        Second = second;
    }

    /// <summary>Returns the text.</summary>
    /// <returns>One or two UTF-16 units.</returns>
    public override string ToString()
    {
        return Second is '\0'
            ? First.ToString()
            : $"{First}{Second}";
    }
}
