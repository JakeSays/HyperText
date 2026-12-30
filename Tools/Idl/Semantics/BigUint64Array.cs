// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>BigUint64Array</c>.</summary>
internal sealed class BigUint64Array : BufferType
{
    public static BigUint64Array Instance { get; } = new();

    public override int ElementBits => 64;

    private BigUint64Array()
    {
    }

    public override string ToString() => "BigUint64Array";
}
