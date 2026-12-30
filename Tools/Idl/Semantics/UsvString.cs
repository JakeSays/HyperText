// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>USVString</c>: Unicode scalar values, so unpaired surrogates cannot occur.</summary>
internal sealed class UsvString : StringType
{
    public static UsvString Instance { get; } = new();

    private UsvString()
    {
    }

    public override string ToString() => "USVString";
}
