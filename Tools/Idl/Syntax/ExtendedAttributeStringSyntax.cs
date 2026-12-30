// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>[ReflectAs="value"]</c> — an identifier assigned a string literal.</summary>
internal sealed class ExtendedAttributeStringSyntax : ExtendedAttributeSyntax
{
    public required StringLiteralSyntax Value { get; init; }

    public ExtendedAttributeStringSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeStringSyntax(SourceLocation location, Identifier name,
        StringLiteralSyntax value)
    {
        Location = location;
        Name = name;
        Value = value;
    }
}
