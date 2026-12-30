// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>null</c>.</summary>
internal sealed class NullLiteralSyntax : LiteralSyntax
{
    public NullLiteralSyntax()
    {
    }

    [SetsRequiredMembers]
    public NullLiteralSyntax(SourceLocation location)
    {
        Location = location;
    }
}
