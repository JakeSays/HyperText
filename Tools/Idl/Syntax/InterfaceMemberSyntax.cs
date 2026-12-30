// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;

namespace HyperText.Idl.Syntax;

/// <summary>
/// A member of an interface, mixin or namespace body. As with definitions, the grammar pairs every
/// member with an extended attribute list.
/// </summary>
internal abstract class InterfaceMemberSyntax : SyntaxNode
{
    public required ImmutableArray<ExtendedAttributeSyntax> ExtendedAttributes { get; init; }

    /// <summary>
    /// The conditional directives this member sits inside, outermost first, or empty when it is
    /// unconditional. Every one must hold for the member to reach the semantic tree.
    /// </summary>
    public ImmutableArray<ConditionalGuardSyntax> Guards { get; init; } = [];
}
