// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// An interface, assembled from its primary definition plus every <c>partial interface</c> and
/// every mixin included into it. Those are gone by this point: there is no partial and no
/// <c>includes</c> in the semantic tree, only the interface they add up to.
/// </summary>
/// <remarks>
/// <see cref="Members"/> is in declaration order, and stays that way through the merge — the
/// primary definition's members first, then each partial's, then each mixin's, each run in the
/// order it was written. Any name lookup is built alongside the list rather than replacing it.
/// </remarks>
internal sealed class InterfaceDefinition : NamedDefinition
{
    /// <summary>
    /// The <c>: Base</c> clause, resolved, or null when the interface inherits nothing. A
    /// <see cref="TypeReference"/> because it is a use of a type like any other and carries the
    /// location a cycle or unknown-name diagnostic needs to point at.
    /// </summary>
    /// <remarks>
    /// Its <c>Nullable</c> is always false and its extended attributes always empty — the grammar's
    /// <c>Inheritance</c> admits neither. That the target is an interface is a validation rule, not
    /// a type-system guarantee, so a chain walk casts.
    /// </remarks>
    public TypeReference? Inherits { get; init; }

    /// <summary>In declaration order, and it stays that way through the merge: the primary
    /// definition's members first, then each partial's, then each mixin's.</summary>
    public required ImmutableArray<MemberDefinition> Members { get; init; }

    /// <summary>Every place this interface was written: the primary definition and each
    /// <c>partial</c>. <see cref="TypeDefinition.Location"/> is the primary one.</summary>
    public ImmutableArray<SourceLocation> PartialLocations { get; init; } = [];

    public InterfaceDefinition()
    {
    }

    [SetsRequiredMembers]
    public InterfaceDefinition(SourceLocation location, Identifier name,
        ImmutableArray<MemberDefinition> members)
    {
        Location = location;
        Name = name;
        Members = members;
    }
}
