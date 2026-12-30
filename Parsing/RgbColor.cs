namespace HyperText.Parsing;

// An opaque color. Old attributes cannot express transparency.
internal readonly struct RgbColor
{
    public byte Red { get; }

    public byte Green { get; }

    public byte Blue { get; }

    public RgbColor(byte red, byte green, byte blue)
    {
        Red = red;
        Green = green;
        Blue = blue;
    }

    // The bytes of the number are alpha, red, green and blue.
    public uint ToNumber()
    {
        const uint Opaque = 0xFF000000;
        return Opaque | ((uint)Red << 16) | ((uint)Green << 8) | Blue;
    }

    public override string ToString()
    {
        return $"#{Red:X2}{Green:X2}{Blue:X2}";
    }
}
