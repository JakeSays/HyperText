using System;

namespace HyperText.Layout.Images;

internal static class PngFormat
{
    // The bytes at the start of every PNG file
    public static ReadOnlySpan<byte> Signature => [0x89, (byte)'P', (byte)'N', (byte)'G', (byte)'\r', (byte)'\n', 0x1A, (byte)'\n'];
}
