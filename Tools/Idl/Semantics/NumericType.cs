// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// The spec's "numeric types": the eight integers and the four floating point types. A defined
/// term, and the thing <see cref="PrimitiveType"/> is mostly made of.
/// </summary>
internal abstract class NumericType : PrimitiveType
{
    /// <summary>Width in bits. Every numeric type has one, and it is the axis most consumers
    /// actually care about.</summary>
    public abstract int Bits { get; }
}
