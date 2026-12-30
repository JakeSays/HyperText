// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>unsigned long</c>, a 32-bit unsigned integer.</summary>
internal sealed class UnsignedLong : IntegerType
{
    public static UnsignedLong Instance { get; } = new();

    public override int Bits => 32;

    public override bool Unsigned => true;

    private UnsignedLong()
    {
    }

    public override string ToString() => "unsigned long";
}
