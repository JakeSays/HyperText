// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>An identifier assigned a parenthesized list of integer literals.</summary>
internal sealed class ExtendedAttributeIntegerListSyntax : ExtendedAttributeSyntax,
    IEnumerable<IntegerLiteralSyntax>
{
    public required ImmutableArray<IntegerLiteralSyntax> Values { get; init; }

    public ExtendedAttributeIntegerListSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeIntegerListSyntax(SourceLocation location, Identifier name,
        ImmutableArray<IntegerLiteralSyntax> values)
    {
        Location = location;
        Name = name;
        Values = values;
    }

    public IEnumerator<IntegerLiteralSyntax> GetEnumerator()
    {
        return ((IEnumerable<IntegerLiteralSyntax>)Values).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
