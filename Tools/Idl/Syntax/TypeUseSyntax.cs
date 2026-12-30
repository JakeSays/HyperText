// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// A type as written at a use site: the grammar's <c>TypeWithExtendedAttributes</c>, and its
/// unattributed sibling <c>Type</c>, and <c>UnionMemberType</c>. Positions that take a bare
/// <c>Type</c> — a return type, a promise result, a variadic argument, a callback result — get an
/// empty attribute list.
/// </summary>
internal sealed class TypeUseSyntax : SyntaxNode
{
    public required ImmutableArray<ExtendedAttributeSyntax> ExtendedAttributes { get; init; }

    public required TypeSyntax Type { get; init; }

    public TypeUseSyntax()
    {
    }

    [SetsRequiredMembers]
    public TypeUseSyntax(SourceLocation location, TypeSyntax type,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        Type = type;
        ExtendedAttributes = extendedAttributes;
    }

    [SetsRequiredMembers]
    public TypeUseSyntax(SourceLocation location, TypeSyntax type)
    {
        Location = location;
        Type = type;
        ExtendedAttributes = [];
    }
}
