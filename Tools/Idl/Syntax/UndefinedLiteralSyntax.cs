// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>undefined</c> as a default value, distinct from the type of the same spelling.
/// </summary>
internal sealed class UndefinedLiteralSyntax : LiteralSyntax
{
    public UndefinedLiteralSyntax()
    {
    }

    [SetsRequiredMembers]
    public UndefinedLiteralSyntax(SourceLocation location)
    {
        Location = location;
    }
}
