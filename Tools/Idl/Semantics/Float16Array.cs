// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>Float16Array</c>. No IDL scalar corresponds to it — there is no 16-bit float
/// type.</summary>
internal sealed class Float16Array : BufferType
{
    public static Float16Array Instance { get; } = new();

    public override int ElementBits => 16;

    private Float16Array()
    {
    }

    public override string ToString() => "Float16Array";
}
