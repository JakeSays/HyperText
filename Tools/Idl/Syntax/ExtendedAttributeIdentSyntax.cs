// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>[PutForwards=name]</c> — an identifier assigned a single identifier.</summary>
internal sealed class ExtendedAttributeIdentSyntax : ExtendedAttributeSyntax
{
    public required Identifier Identity { get; init; }

    public ExtendedAttributeIdentSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeIdentSyntax(SourceLocation location, Identifier name,
        Identifier identity)
    {
        Location = location;
        Name = name;
        Identity = identity;
    }
}
