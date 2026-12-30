// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>identifier "=" "(" IdentifierList ")"</c>, as in <c>[Exposed=(Window,Worker)]</c>.
/// </summary>
internal sealed class ExtendedAttributeIdentListSyntax : ExtendedAttributeSyntax,
    IEnumerable<Identifier>
{
    public required ImmutableArray<Identifier> Identities { get; init; }

    public ExtendedAttributeIdentListSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeIdentListSyntax(SourceLocation location, Identifier name,
        ImmutableArray<Identifier> values)
    {
        Location = location;
        Name = name;
        Identities = values;
    }

    public IEnumerator<Identifier> GetEnumerator()
    {
        return ((IEnumerable<Identifier>)Identities).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
