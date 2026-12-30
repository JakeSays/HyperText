// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>InterfaceRest</c>: <c>identifier Inheritance "{" InterfaceMembers "}" ";"</c>.
/// </summary>
internal sealed class InterfaceDefinitionSyntax : DefinitionSyntax
{
    public required Identifier Name { get; init; }

    /// <summary>
    /// The inherited interface name, or null when the <c>Inheritance</c> production took its
    /// epsilon branch.
    /// </summary>
    public required Identifier? Inherits { get; init; }

    /// <summary>
    /// True for <c>partial interface</c>, which the grammar reaches through a separate production
    /// and which may carry neither inheritance nor a constructor.
    /// </summary>
    public bool IsPartial { get; init; }

    public required ImmutableArray<InterfaceMemberSyntax> Members { get; init; }

    public InterfaceDefinitionSyntax()
    {
    }

    [SetsRequiredMembers]
    public InterfaceDefinitionSyntax(SourceLocation location, Identifier name,
        Identifier? inherits, ImmutableArray<InterfaceMemberSyntax> members,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes, bool isPartial)
    {
        Location = location;
        Name = name;
        Inherits = inherits;
        Members = members;
        ExtendedAttributes = extendedAttributes;
        IsPartial = isPartial;
    }
}
