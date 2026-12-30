// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// The four floating point types: two widths crossed with the restriction. Each is its own class,
/// matching the spec, which gives all four their own definition sections just as it does the eight
/// integers.
/// </summary>
internal abstract class FloatType : NumericType
{
    /// <summary>
    /// False for the <c>unrestricted</c> forms. A restricted type holds finite values only, and
    /// its binding conversion throws a <c>TypeError</c> on <c>NaN</c>, <c>+∞</c> or <c>−∞</c> —
    /// which is the whole reason the unrestricted forms exist.
    /// </summary>
    public abstract bool Restricted { get; }
}
