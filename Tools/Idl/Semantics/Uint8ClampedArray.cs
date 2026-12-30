// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Uint8ClampedArray</c>: 8-bit unsigned elements, clamped rather than wrapped on
/// conversion.</summary>
internal sealed class Uint8ClampedArray : BufferType
{
    public static Uint8ClampedArray Instance { get; } = new();

    public override int ElementBits => 8;

    private Uint8ClampedArray()
    {
    }

    public override string ToString() => "Uint8ClampedArray";
}
