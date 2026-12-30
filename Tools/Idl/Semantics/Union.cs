// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>(A or B or C)</c>. At least two members, and they must be pairwise distinguishable — the rule
/// that lets a binding decide which arm an incoming value belongs to without ambiguity.
/// </summary>
/// <remarks>
/// A <see cref="TypeDefinition"/> rather than an interned type: it is written at a place, and the
/// distinguishability diagnostic needs to point there. Two identical unions in different files are
/// therefore two objects, which is right — they were written twice.
///
/// Nesting is kept as written: <c>(A or (B or C))</c> stays two unions. The spec's "flattened
/// member types" is computed where a rule needs it — see the attribute-type check in the validator
/// — rather than baked in here, so nothing is lost.
/// </remarks>
internal sealed class Union : TypeDefinition, IEnumerable<TypeReference>
{
    public required ImmutableArray<TypeReference> MemberTypes { get; init; }

    public Union()
    {
    }

    [SetsRequiredMembers]
    public Union(SourceLocation location, ImmutableArray<TypeReference> memberTypes)
    {
        Location = location;
        MemberTypes = memberTypes;
    }

    public IEnumerator<TypeReference> GetEnumerator() =>
        ((IEnumerable<TypeReference>)MemberTypes).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString() => $"({string.Join(" or ", MemberTypes)})";
}
