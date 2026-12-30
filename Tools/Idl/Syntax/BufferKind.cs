// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Syntax;

/// <summary>The grammar's <c>BufferRelatedType</c> alternatives.</summary>
internal enum BufferKind
{
    ArrayBuffer,
    SharedArrayBuffer,
    DataView,
    Int8Array,
    Int16Array,
    Int32Array,
    Uint8Array,
    Uint16Array,
    Uint32Array,
    Uint8ClampedArray,
    BigInt64Array,
    BigUint64Array,
    Float16Array,
    Float32Array,
    Float64Array,
}
