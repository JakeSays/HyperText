// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>(A or B or C)</c>. The grammar requires at least two member types. A member is either an
/// attributed distinguishable type or a nested union, which takes no attributes; both arrive as a
/// <see cref="TypeUseSyntax"/>, the nested case with an empty attribute list.
/// </summary>
internal sealed class UnionSyntax : TypeSyntax, IEnumerable<TypeUseSyntax>
{
    public required ImmutableArray<TypeUseSyntax> MemberTypes { get; init; }

    public bool Nullable { get; init; }

    public UnionSyntax()
    {
    }

    [SetsRequiredMembers]
    public UnionSyntax(SourceLocation location, ImmutableArray<TypeUseSyntax> memberTypes,
        bool nullable)
    {
        Location = location;
        MemberTypes = memberTypes;
        Nullable = nullable;
    }

    public IEnumerator<TypeUseSyntax> GetEnumerator()
    {
        return ((IEnumerable<TypeUseSyntax>)MemberTypes).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
