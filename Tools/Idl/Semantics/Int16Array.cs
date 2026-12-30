// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Int16Array</c>.</summary>
internal sealed class Int16Array : BufferType
{
    public static Int16Array Instance { get; } = new();

    public override int ElementBits => 16;

    private Int16Array()
    {
    }

    public override string ToString() => "Int16Array";
}
