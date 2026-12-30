// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>dictionary Name : Base { … };</c>.</summary>
internal sealed class DictionaryDefinitionSyntax : DefinitionSyntax
{
    public required Identifier Name { get; init; }

    /// <summary>
    /// The inherited dictionary name, or null when the <c>Inheritance</c> production took its
    /// epsilon branch. Always null on a partial, which the grammar reaches through
    /// <c>PartialDictionary</c>.
    /// </summary>
    public required Identifier? Inherits { get; init; }

    public bool IsPartial { get; init; }

    public required ImmutableArray<DictionaryMemberSyntax> Members { get; init; }

    public DictionaryDefinitionSyntax()
    {
    }

    [SetsRequiredMembers]
    public DictionaryDefinitionSyntax(SourceLocation location, Identifier name,
        Identifier? inherits, ImmutableArray<DictionaryMemberSyntax> members,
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
