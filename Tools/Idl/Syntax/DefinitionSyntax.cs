// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;

namespace HyperText.Idl.Syntax;

/// <summary>
/// A top-level IDL definition. The grammar pairs every one with an extended attribute list, which
/// is empty when the list took its epsilon branch.
/// </summary>
internal abstract class DefinitionSyntax : SyntaxNode
{
    public required ImmutableArray<ExtendedAttributeSyntax> ExtendedAttributes { get; init; }

    /// <summary>
    /// The conditional directives this definition sits inside, outermost first, or empty when it is
    /// unconditional. Every one must hold for the definition to reach the semantic tree; lowering
    /// evaluates them against the defines and drops what does not survive.
    /// </summary>
    public ImmutableArray<ConditionalGuardSyntax> Guards { get; init; } = [];
}
