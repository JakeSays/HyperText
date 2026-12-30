// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>typedef (Blob or DOMString) BlobPart;</c>. Lowering resolves typedefs through, so nothing
/// downstream of the semantic tree sees one.
/// </summary>
internal sealed class TypedefDefinitionSyntax : DefinitionSyntax
{
    public required Identifier Name { get; init; }

    public required TypeUseSyntax Type { get; init; }

    public TypedefDefinitionSyntax()
    {
    }

    [SetsRequiredMembers]
    public TypedefDefinitionSyntax(SourceLocation location, Identifier name, TypeUseSyntax type,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        Name = name;
        Type = type;
        ExtendedAttributes = extendedAttributes;
    }
}
