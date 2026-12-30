// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>DOMString</c>: a sequence of 16-bit code units, unpaired surrogates included.
/// </summary>
internal sealed class DomString : StringType
{
    public static DomString Instance { get; } = new();

    private DomString()
    {
    }

    public override string ToString() => "DOMString";
}
