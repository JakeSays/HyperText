// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>[NamedConstructor=Audio(DOMString src)]</c> — an identifier assigned a named argument list.
/// </summary>
internal sealed class ExtendedAttributeNamedArgListSyntax
    : ExtendedAttributeSyntax, IEnumerable<ArgumentSyntax>
{
    public required Identifier Identity { get; init; }

    public required ImmutableArray<ArgumentSyntax> Arguments { get; init; }

    public ExtendedAttributeNamedArgListSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeNamedArgListSyntax(SourceLocation location, Identifier name,
        Identifier identity, ImmutableArray<ArgumentSyntax> arguments)
    {
        Location = location;
        Name = name;
        Identity = identity;
        Arguments = arguments;
    }

    public IEnumerator<ArgumentSyntax> GetEnumerator()
    {
        return ((IEnumerable<ArgumentSyntax>)Arguments).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
