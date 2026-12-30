// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>float</c>: finite single-precision values only.</summary>
internal sealed class Float32 : FloatType
{
    public static Float32 Instance { get; } = new();

    public override int Bits => 32;

    public override bool Restricted => true;

    private Float32()
    {
    }

    public override string ToString() => "float";
}
