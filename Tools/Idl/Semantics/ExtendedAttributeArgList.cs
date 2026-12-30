// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>[Constructor(double x, double y)]</c>. The parameters are resolved, which is the whole reason
/// the semantic tree needs its own extended attributes rather than reusing the syntax ones.
/// </summary>
internal sealed class ExtendedAttributeArgList : ExtendedAttribute, IEnumerable<ParameterDefinition>
{
    public required ImmutableArray<ParameterDefinition> Parameters { get; init; }

    public ExtendedAttributeArgList()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeArgList(SourceLocation location, Identifier name,
        ImmutableArray<ParameterDefinition> parameters)
    {
        Location = location;
        Name = name;
        Parameters = parameters;
    }

    public IEnumerator<ParameterDefinition> GetEnumerator() =>
        ((IEnumerable<ParameterDefinition>)Parameters).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
