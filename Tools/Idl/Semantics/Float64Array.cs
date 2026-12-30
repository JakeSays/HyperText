// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Float64Array</c>.</summary>
internal sealed class Float64Array : BufferType
{
    public static Float64Array Instance { get; } = new();

    public override int ElementBits => 64;

    private Float64Array()
    {
    }

    public override string ToString() => "Float64Array";
}
