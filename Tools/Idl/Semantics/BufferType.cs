// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// The grammar's <c>BufferRelatedType</c>: the two buffers, the view, and the twelve typed arrays.
/// </summary>
/// <remarks>
/// <see cref="ElementBits"/> is zero for <c>ArrayBuffer</c>, <c>SharedArrayBuffer</c> and
/// <c>DataView</c>, which have no element type — they are raw storage and a reader over it. For the
/// typed arrays it is the width of one element, which is the thing a binding needs to know.
/// </remarks>
internal abstract class BufferType : IdlType
{
    public abstract int ElementBits { get; }

    /// <summary>False for the three that are not typed arrays.</summary>
    public bool IsTypedArray => ElementBits > 0;
}
