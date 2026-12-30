// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>ByteString</c>: a sequence of bytes, each in 0…255.</summary>
internal sealed class ByteString : StringType
{
    public static ByteString Instance { get; } = new();

    private ByteString()
    {
    }

    public override string ToString() => "ByteString";
}
