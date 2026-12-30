// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>unsigned short</c>, a 16-bit unsigned integer.</summary>
internal sealed class UnsignedShort : IntegerType
{
    public static UnsignedShort Instance { get; } = new();

    public override int Bits => 16;

    public override bool Unsigned => true;

    private UnsignedShort()
    {
    }

    public override string ToString() => "unsigned short";
}
