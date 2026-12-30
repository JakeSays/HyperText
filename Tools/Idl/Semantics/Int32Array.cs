// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Int32Array</c>.</summary>
internal sealed class Int32Array : BufferType
{
    public static Int32Array Instance { get; } = new();

    public override int ElementBits => 32;

    private Int32Array()
    {
    }

    public override string ToString() => "Int32Array";
}
