// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>long long</c>, a 64-bit signed integer.</summary>
internal sealed class LongLong : IntegerType
{
    public static LongLong Instance { get; } = new();

    public override int Bits => 64;

    public override bool Unsigned => false;

    private LongLong()
    {
    }

    public override string ToString() => "long long";
}
