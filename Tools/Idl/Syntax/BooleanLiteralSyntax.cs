// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>true</c> or <c>false</c>.</summary>
internal sealed class BooleanLiteralSyntax : LiteralSyntax
{
    public required bool Value { get; init; }

    public BooleanLiteralSyntax()
    {
    }

    [SetsRequiredMembers]
    public BooleanLiteralSyntax(SourceLocation location, bool value)
    {
        Location = location;
        Value = value;
    }
}
