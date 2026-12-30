// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary><c>[Exposed=(Window,Worker)]</c> — a parenthesized list of identifiers.</summary>
internal sealed class ExtendedAttributeIdentList : ExtendedAttribute, IEnumerable<Identifier>
{
    public required ImmutableArray<Identifier> Identities { get; init; }

    public ExtendedAttributeIdentList()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeIdentList(SourceLocation location, Identifier name,
        ImmutableArray<Identifier> identities)
    {
        Location = location;
        Name = name;
        Identities = identities;
    }

    public IEnumerator<Identifier> GetEnumerator() =>
        ((IEnumerable<Identifier>)Identities).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
