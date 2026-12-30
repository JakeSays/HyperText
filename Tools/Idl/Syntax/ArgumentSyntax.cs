// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// One entry of an argument list. The grammar splits <c>ArgumentRest</c> into an optional form that
/// may carry a default and a positional form that may be variadic; the two flags record which was
/// written, and only one of them can be set.
/// </summary>
internal sealed class ArgumentSyntax : SyntaxNode
{
    public required ImmutableArray<ExtendedAttributeSyntax> ExtendedAttributes { get; init; }

    public required TypeUseSyntax Type { get; init; }

    public required Identifier Name { get; init; }

    public bool Optional { get; init; }

    public bool Variadic { get; init; }

    /// <summary>The value after <c>=</c>, or null when the <c>Default</c> production took its
    /// epsilon branch.</summary>
    public LiteralSyntax? Default { get; init; }

    public ArgumentSyntax()
    {
    }

    [SetsRequiredMembers]
    public ArgumentSyntax(SourceLocation location, TypeUseSyntax type, Identifier name,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes, bool optional, bool variadic,
        LiteralSyntax? defaultValue)
    {
        Location = location;
        Type = type;
        Name = name;
        ExtendedAttributes = extendedAttributes;
        Optional = optional;
        Variadic = variadic;
        Default = defaultValue;
    }
}
