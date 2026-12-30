// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>dictionary Options : Base { … };</c>, with every <c>partial dictionary</c> merged in.
/// </summary>
/// <remarks>
/// <see cref="Members"/> holds only this dictionary's own; inherited ones are reached through
/// <see cref="Inherits"/>. That matters because the spec orders a dictionary's members by
/// inheritance depth first and alphabetically within each level, so a consumer that needs the
/// combined order has to walk the chain deliberately rather than read a pre-flattened list.
/// </remarks>
internal sealed class DictionaryDefinition : NamedDefinition
{
    /// <summary>
    /// The <c>: Base</c> clause, resolved, or null when the dictionary inherits nothing. A
    /// <see cref="TypeReference"/> for the same reason an interface's is: it is a use of a type and
    /// carries the location a diagnostic points at. That the target is a dictionary is a validation
    /// rule.
    /// </summary>
    public TypeReference? Inherits { get; init; }

    public required ImmutableArray<DictionaryMemberDefinition> Members { get; init; }

    public ImmutableArray<SourceLocation> PartialLocations { get; init; } = [];

    public DictionaryDefinition()
    {
    }

    [SetsRequiredMembers]
    public DictionaryDefinition(SourceLocation location, Identifier name,
        ImmutableArray<DictionaryMemberDefinition> members)
    {
        Location = location;
        Name = name;
        Members = members;
    }
}
