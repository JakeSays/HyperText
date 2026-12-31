// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>unrestricted double</c>: double precision including the infinities and NaN.
/// </summary>
internal sealed class UnrestrictedFloat64 : FloatType
{
    public static UnrestrictedFloat64 Instance { get; } = new();

    public override int Bits => 64;

    public override bool Restricted => false;

    private UnrestrictedFloat64()
    {
    }

    public override string ToString() => "unrestricted double";
}
