// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Float32Array</c>.</summary>
internal sealed class Float32Array : BufferType
{
    public static Float32Array Instance { get; } = new();

    public override int ElementBits => 32;

    private Float32Array()
    {
    }

    public override string ToString() => "Float32Array";
}
