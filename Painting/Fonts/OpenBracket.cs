using HarfBuzzSharp;

namespace HyperText.Painting.Fonts;

// An opening bracket whose partner has not appeared yet. Both have the same script.
internal readonly struct OpenBracket
{
    public char Character { get; }

    public Script Script { get; }

    public OpenBracket(char character, Script script)
    {
        Character = character;
        Script = script;
    }
}
