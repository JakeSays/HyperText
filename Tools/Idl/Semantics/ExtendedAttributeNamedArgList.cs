// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>[NamedConstructor=Audio(DOMString src)]</c> — a name, an identity, and a resolved parameter
/// list.
/// </summary>
internal sealed class ExtendedAttributeNamedArgList
    : ExtendedAttribute, IEnumerable<ParameterDefinition>
{
    public required Identifier Identity { get; init; }

    public required ImmutableArray<ParameterDefinition> Parameters { get; init; }

    public ExtendedAttributeNamedArgList()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeNamedArgList(SourceLocation location, Identifier name,
        Identifier identity, ImmutableArray<ParameterDefinition> parameters)
    {
        Location = location;
        Name = name;
        Identity = identity;
        Parameters = parameters;
    }

    public IEnumerator<ParameterDefinition> GetEnumerator() =>
        ((IEnumerable<ParameterDefinition>)Parameters).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
