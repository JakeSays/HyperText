// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Int8Array</c>.</summary>
internal sealed class Int8Array : BufferType
{
    public static Int8Array Instance { get; } = new();

    public override int ElementBits => 8;

    private Int8Array()
    {
    }

    public override string ToString() => "Int8Array";
}
