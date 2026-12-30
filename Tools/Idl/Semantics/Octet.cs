// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>octet</c>, an 8-bit unsigned integer.</summary>
internal sealed class Octet : IntegerType
{
    public static Octet Instance { get; } = new();

    public override int Bits => 8;

    public override bool Unsigned => true;

    private Octet()
    {
    }

    public override string ToString() => "octet";
}
