// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>[Constructor(double x, double y)]</c> — an identifier followed by an argument
/// list.</summary>
internal sealed class ExtendedAttributeArgListSyntax
    : ExtendedAttributeSyntax, IEnumerable<ArgumentSyntax>
{
    public required ImmutableArray<ArgumentSyntax> Arguments { get; init; }

    public ExtendedAttributeArgListSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeArgListSyntax(SourceLocation location, Identifier name,
        ImmutableArray<ArgumentSyntax> arguments)
    {
        Location = location;
        Name = name;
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
