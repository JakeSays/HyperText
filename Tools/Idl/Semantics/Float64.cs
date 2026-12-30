// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>double</c>: finite double-precision values only.</summary>
internal sealed class Float64 : FloatType
{
    public static Float64 Instance { get; } = new();

    public override int Bits => 64;

    public override bool Restricted => true;

    private Float64()
    {
    }

    public override string ToString() => "double";
}
