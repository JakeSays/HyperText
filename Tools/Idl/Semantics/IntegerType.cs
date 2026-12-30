// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// The eight integer types, in signed and unsigned pairs at 8, 16, 32 and 64 bits. Each is its own
/// class rather than a width plus a flag, so a consumer switches on the type and the eight are
/// singletons that compare by reference.
/// </summary>
/// <remarks>
/// The 8-bit pair is spelled <c>byte</c> and <c>octet</c> rather than <c>byte</c> and
/// <c>unsigned byte</c> — inherited from OMG IDL, where <c>octet</c> was the byte type. That is the
/// only irregularity in the family.
/// </remarks>
internal abstract class IntegerType : NumericType
{
    public abstract bool Unsigned { get; }
}
