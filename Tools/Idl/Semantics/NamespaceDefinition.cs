// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>namespace Name { … };</c>, with every <c>partial namespace</c> merged in. **Not a type** —
/// a namespace is an object on the global, not something a member can be declared as.
/// </summary>
internal sealed class NamespaceDefinition : LocatedSymbol
{
    public required Identifier Name { get; init; }

    /// <summary>In declaration order. The grammar admits only regular operations, read-only
    /// attributes and constants.</summary>
    public required ImmutableArray<MemberDefinition> Members { get; init; }

    public ImmutableArray<SourceLocation> PartialLocations { get; init; } = [];

    public ExtendedAttributeList ExtendedAttributes { get; init; } = ExtendedAttributeList.Empty;

    public NamespaceDefinition()
    {
    }

    [SetsRequiredMembers]
    public NamespaceDefinition(SourceLocation location, Identifier name,
        ImmutableArray<MemberDefinition> members)
    {
        Location = location;
        Name = name;
        Members = members;
    }

    public override string ToString() => Name.Text;
}
