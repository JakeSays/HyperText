using System.Text;

namespace HyperText.Dom;

// Tells its owner about a character that an encoding lacks, and does not replace it.
internal sealed class MissingCharacterFallback : EncoderFallback
{
    private Rune? _missingCharacter;

    public override int MaxCharCount => 0;

    public override EncoderFallbackBuffer CreateFallbackBuffer()
    {
        return new MissingCharacterBuffer(this);
    }

    public void Report(Rune character)
    {
        _missingCharacter = character;
    }

    // Returns the character since the last call, or null.
    public Rune? RemoveMissingCharacter()
    {
        var character = _missingCharacter;
        _missingCharacter = null;
        return character;
    }
}
