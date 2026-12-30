using System.Text;

namespace HyperText.Dom;

// The part of a MissingCharacterFallback that .NET calls. The replacement is always empty.
internal sealed class MissingCharacterBuffer : EncoderFallbackBuffer
{
    private readonly MissingCharacterFallback _fallback;

    public override int Remaining => 0;

    public MissingCharacterBuffer(MissingCharacterFallback fallback)
    {
        _fallback = fallback;
    }

    public override bool Fallback(char charUnknown, int index)
    {
        var character = Rune.TryCreate(charUnknown, out var valid)
            ? valid
            : Rune.ReplacementChar;
        _fallback.Report(character);
        return false;
    }

    public override bool Fallback(char charUnknownHigh, char charUnknownLow, int index)
    {
        _fallback.Report(new Rune(charUnknownHigh, charUnknownLow));
        return false;
    }

    public override char GetNextChar()
    {
        return '\0';
    }

    public override bool MovePrevious()
    {
        return false;
    }
}
