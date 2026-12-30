// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>long</c>, a 32-bit signed integer.</summary>
internal sealed class Long : IntegerType
{
    public static Long Instance { get; } = new();

    public override int Bits => 32;

    public override bool Unsigned => false;

    private Long()
    {
    }

    public override string ToString() => "long";
}
