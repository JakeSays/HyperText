// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>SharedArrayBuffer</c>: raw bytes shareable between agents.</summary>
internal sealed class SharedArrayBuffer : BufferType
{
    public static SharedArrayBuffer Instance { get; } = new();

    public override int ElementBits => 0;

    private SharedArrayBuffer()
    {
    }

    public override string ToString() => "SharedArrayBuffer";
}
