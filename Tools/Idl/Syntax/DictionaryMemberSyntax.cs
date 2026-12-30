// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// One member of a dictionary body. The grammar's two <c>DictionaryMemberRest</c> alternatives are
/// distinguished by <see cref="Required"/>; only the other one may carry a default.
/// </summary>
internal sealed class DictionaryMemberSyntax : SyntaxNode
{
    public required ImmutableArray<ExtendedAttributeSyntax> ExtendedAttributes { get; init; }

    /// <summary>
    /// The conditional directives this member sits inside, outermost first, or empty when it is
    /// unconditional. Every one must hold for the member to reach the semantic tree.
    /// </summary>
    public ImmutableArray<ConditionalGuardSyntax> Guards { get; init; } = [];

    public required TypeUseSyntax Type { get; init; }

    public required Identifier Name { get; init; }

    public bool Required { get; init; }

    /// <summary>The value after <c>=</c>, or null when the <c>Default</c> production took its
    /// epsilon branch.</summary>
    public LiteralSyntax? Default { get; init; }

    public DictionaryMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public DictionaryMemberSyntax(SourceLocation location, TypeUseSyntax type, Identifier name,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes, bool required,
        LiteralSyntax? defaultValue)
    {
        Location = location;
        Type = type;
        Name = name;
        ExtendedAttributes = extendedAttributes;
        Required = required;
        Default = defaultValue;
    }
}
