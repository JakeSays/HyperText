// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>An identifier assigned a decimal literal.</summary>
internal sealed class ExtendedAttributeDecimalSyntax : ExtendedAttributeSyntax
{
    public required FloatLiteralSyntax Value { get; init; }

    public ExtendedAttributeDecimalSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeDecimalSyntax(SourceLocation location, Identifier name,
        FloatLiteralSyntax value)
    {
        Location = location;
        Name = name;
        Value = value;
    }
}
