// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// A complex type that was written somewhere: an interface, a dictionary, an enumeration, a
/// callback, a union. Unlike the interned types it has a place in a file, so a diagnostic about it
/// has somewhere to point.
/// </summary>
/// <remarks>
/// No <c>Name</c> here, because a union is anonymous. The named ones declare their own.
///
/// This is the branch of <see cref="IdlType"/> that carries a location, which is why the tree needs
/// it separately from <see cref="LocatedSymbol"/> — a declared type is already an
/// <see cref="IdlType"/> and cannot derive from both.
/// </remarks>
internal abstract class TypeDefinition : IdlType
{
    public required SourceLocation Location { get; init; }

    /// <summary>
    /// What was written in brackets before the declaration — <c>[Exposed=Window]</c> and the rest.
    /// Empty on a union, which has nowhere to write them.
    /// </summary>
    /// <remarks>
    /// When a definition is spread over partials these are the ones on the primary followed by each
    /// partial's, in the order the documents were given.
    /// </remarks>
    public ExtendedAttributeList ExtendedAttributes { get; init; } = ExtendedAttributeList.Empty;
}
