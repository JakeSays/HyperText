// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>ArrayBuffer</c>: raw bytes with no element type.</summary>
internal sealed class ArrayBuffer : BufferType
{
    public static ArrayBuffer Instance { get; } = new();

    public override int ElementBits => 0;

    private ArrayBuffer()
    {
    }

    public override string ToString() => "ArrayBuffer";
}
