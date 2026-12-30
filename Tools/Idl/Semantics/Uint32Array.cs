// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Uint32Array</c>.</summary>
internal sealed class Uint32Array : BufferType
{
    public static Uint32Array Instance { get; } = new();

    public override int ElementBits => 32;

    private Uint32Array()
    {
    }

    public override string ToString() => "Uint32Array";
}
