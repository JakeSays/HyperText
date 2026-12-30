// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// A string literal, with the surrounding quotes removed. WebIDL strings have no escape sequences,
/// so the text between the quotes is the value.
/// </summary>
internal sealed class StringLiteralSyntax : LiteralSyntax
{
    public required string Value { get; init; }

    public StringLiteralSyntax()
    {
    }

    [SetsRequiredMembers]
    public StringLiteralSyntax(SourceLocation location, string value)
    {
        Location = location;
        Value = value;
    }
}
