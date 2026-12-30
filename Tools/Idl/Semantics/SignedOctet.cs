// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>byte</c>, an 8-bit signed integer.</summary>
internal sealed class SignedOctet : IntegerType
{
    public static SignedOctet Instance { get; } = new();

    public override int Bits => 8;

    public override bool Unsigned => false;

    private SignedOctet()
    {
    }

    public override string ToString() => "byte";
}
