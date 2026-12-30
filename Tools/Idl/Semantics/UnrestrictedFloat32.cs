// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>unrestricted float</c>: single precision including the infinities and NaN.</summary>
internal sealed class UnrestrictedFloat32 : FloatType
{
    public static UnrestrictedFloat32 Instance { get; } = new();

    public override int Bits => 32;

    public override bool Restricted => false;

    private UnrestrictedFloat32()
    {
    }

    public override string ToString() => "unrestricted float";
}
