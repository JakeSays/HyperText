// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>callback EventHandler = undefined (Event event);</c>.</summary>
internal sealed class CallbackDefinitionSyntax : DefinitionSyntax
{
    public required Identifier Name { get; init; }

    public required TypeUseSyntax ReturnType { get; init; }

    public required ImmutableArray<ArgumentSyntax> Arguments { get; init; }

    public CallbackDefinitionSyntax()
    {
    }

    [SetsRequiredMembers]
    public CallbackDefinitionSyntax(SourceLocation location, Identifier name,
        TypeUseSyntax returnType, ImmutableArray<ArgumentSyntax> arguments,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        Name = name;
        ReturnType = returnType;
        Arguments = arguments;
        ExtendedAttributes = extendedAttributes;
    }
}
