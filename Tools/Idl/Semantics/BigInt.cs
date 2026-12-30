// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>bigint</c>: an arbitrary-precision integer. A primitive per the spec, but not a
/// numeric type, so it has no width.</summary>
internal sealed class BigInt : PrimitiveType
{
    public static BigInt Instance { get; } = new();

    private BigInt()
    {
    }

    public override string ToString() => "bigint";
}
