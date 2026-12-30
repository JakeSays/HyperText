// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>namespace Name { … };</c>. The grammar admits regular operations, read-only attributes and
/// constants as members.
/// </summary>
internal sealed class NamespaceDefinitionSyntax : DefinitionSyntax
{
    public required Identifier Name { get; init; }

    public bool IsPartial { get; init; }

    public required ImmutableArray<InterfaceMemberSyntax> Members { get; init; }

    public NamespaceDefinitionSyntax()
    {
    }

    [SetsRequiredMembers]
    public NamespaceDefinitionSyntax(SourceLocation location, Identifier name,
        ImmutableArray<InterfaceMemberSyntax> members,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes, bool isPartial)
    {
        Location = location;
        Name = name;
        Members = members;
        ExtendedAttributes = extendedAttributes;
        IsPartial = isPartial;
    }
}
