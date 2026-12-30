// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>[]</c>. The grammar admits no other sequence literal.</summary>
internal sealed class EmptySequenceLiteralSyntax : LiteralSyntax
{
    public EmptySequenceLiteralSyntax()
    {
    }

    [SetsRequiredMembers]
    public EmptySequenceLiteralSyntax(SourceLocation location)
    {
        Location = location;
    }
}
