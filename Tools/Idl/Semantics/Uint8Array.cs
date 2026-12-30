// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Uint8Array</c>.</summary>
internal sealed class Uint8Array : BufferType
{
    public static Uint8Array Instance { get; } = new();

    public override int ElementBits => 8;

    private Uint8Array()
    {
    }

    public override string ToString() => "Uint8Array";
}
