// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>DataView</c>: a reader over a buffer, with no element type of its own.</summary>
internal sealed class DataView : BufferType
{
    public static DataView Instance { get; } = new();

    public override int ElementBits => 0;

    private DataView()
    {
    }

    public override string ToString() => "DataView";
}
