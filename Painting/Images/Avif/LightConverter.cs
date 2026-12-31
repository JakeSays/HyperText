using System;
using System.Numerics;

namespace HyperText.Painting.Images.Avif;

// Adapts a picture with light brighter than white to a usual screen.
internal abstract class LightConverter
{
    private const int ByteCount = 16384;

    // The byte for each amount of light on the screen
    private static readonly byte[] Bytes = CreateBytes();

    // Turns red, green and blue between 0 and 1 into the bytes red, green, blue and 255. The rows
    // have to be in their order from top to bottom.
    public abstract void ConvertRow(int row, ReadOnlySpan<Vector4> source, Span<uint> target);

    // The colors are those of the screen, and 1 is white. Brighter light becomes white, too.
    protected static uint CreatePixel(Vector3 light)
    {
        const uint Opaque = 0xFF000000;
        const int GreenShift = 8;
        const int BlueShift = 16;
        return FindByte(light.X) | (FindByte(light.Y) << GreenShift) | (FindByte(light.Z) << BlueShift) | Opaque;
    }

    private static uint FindByte(float light)
    {
        const float Rounding = 0.5f;
        return Bytes[(int)((Math.Clamp(light, 0, 1) * (ByteCount - 1)) + Rounding)];
    }

    private static byte[] CreateBytes()
    {
        var bytes = new byte[ByteCount];
        for (var i = 0; i < ByteCount; i++)
        {
            bytes[i] = (byte)MathF.Round(CreateSrgb(i / (ByteCount - 1f)) * byte.MaxValue);
        }

        return bytes;
    }

    private static float CreateSrgb(float light)
    {
        const float LinearLimit = 0.0031308f;
        const float LinearSlope = 12.92f;
        const float Scale = 1.055f;
        const float Offset = 0.055f;
        const float Gamma = 2.4f;
        return light <= LinearLimit
            ? light * LinearSlope
            : (Scale * MathF.Pow(light, 1 / Gamma)) - Offset;
    }
}
