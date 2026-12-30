// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>An identifier assigned a parenthesized list of integer literals.</summary>
internal sealed class ExtendedAttributeIntegerList : ExtendedAttribute,
    IEnumerable<IntegerConstant>
{
    public required ImmutableArray<IntegerConstant> Values { get; init; }

    public ExtendedAttributeIntegerList()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeIntegerList(SourceLocation location, Identifier name,
        ImmutableArray<IntegerConstant> values)
    {
        Location = location;
        Name = name;
        Values = values;
    }

    public IEnumerator<IntegerConstant> GetEnumerator() =>
        ((IEnumerable<IntegerConstant>)Values).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
