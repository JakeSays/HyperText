// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>unsigned long long</c>, a 64-bit unsigned integer.</summary>
internal sealed class UnsignedLongLong : IntegerType
{
    public static UnsignedLongLong Instance { get; } = new();

    public override int Bits => 64;

    public override bool Unsigned => true;

    private UnsignedLongLong()
    {
    }

    public override string ToString() => "unsigned long long";
}
