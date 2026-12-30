// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>BigInt64Array</c>.</summary>
internal sealed class BigInt64Array : BufferType
{
    public static BigInt64Array Instance { get; } = new();

    public override int ElementBits => 64;

    private BigInt64Array()
    {
    }

    public override string ToString() => "BigInt64Array";
}
