// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Uint16Array</c>.</summary>
internal sealed class Uint16Array : BufferType
{
    public static Uint16Array Instance { get; } = new();

    public override int ElementBits => 16;

    private Uint16Array()
    {
    }

    public override string ToString() => "Uint16Array";
}
