// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>An identifier assigned an integer literal.</summary>
internal sealed class ExtendedAttributeIntegerSyntax : ExtendedAttributeSyntax
{
    public required IntegerLiteralSyntax Value { get; init; }

    public ExtendedAttributeIntegerSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeIntegerSyntax(SourceLocation location, Identifier name,
        IntegerLiteralSyntax value)
    {
        Location = location;
        Name = name;
        Value = value;
    }
}
