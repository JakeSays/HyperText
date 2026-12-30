// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// A symbol that was written somewhere. Most of the tree is: a member, a parameter, a constant, an
/// extended attribute, a use of a type.
/// </summary>
/// <remarks>
/// The exceptions are why this is not on <see cref="Symbol"/> itself. Interned types have no
/// location — <c>long</c> occurs in a thousand files and is one object — and the declared types
/// cannot derive from here because they already derive from <see cref="IdlType"/>, or from
/// <see cref="StringType"/> in the case of an enumeration. Those declare their own
/// <c>Location</c>.
/// </remarks>
internal abstract class LocatedSymbol : Symbol
{
    public required SourceLocation Location { get; init; }
}
