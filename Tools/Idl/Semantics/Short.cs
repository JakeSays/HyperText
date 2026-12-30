// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>short</c>, a 16-bit signed integer.</summary>
internal sealed class Short : IntegerType
{
    public static Short Instance { get; } = new();

    public override int Bits => 16;

    public override bool Unsigned => false;

    private Short()
    {
    }

    public override string ToString() => "short";
}
