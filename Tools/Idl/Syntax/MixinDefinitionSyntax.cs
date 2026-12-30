// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>interface mixin Name { … };</c>. A mixin takes no inheritance, and the grammar admits a
/// narrower set of members than an interface does.
/// </summary>
internal sealed class MixinDefinitionSyntax : DefinitionSyntax
{
    public required Identifier Name { get; init; }

    public bool IsPartial { get; init; }

    public required ImmutableArray<InterfaceMemberSyntax> Members { get; init; }

    public MixinDefinitionSyntax()
    {
    }

    [SetsRequiredMembers]
    public MixinDefinitionSyntax(SourceLocation location, Identifier name,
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
