// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>async_sequence&lt;T&gt;</c>.</summary>
internal sealed class AsyncSequenceSyntax : TypeSyntax
{
    public required TypeUseSyntax ElementType { get; init; }

    public bool Nullable { get; init; }

    public AsyncSequenceSyntax()
    {
    }

    [SetsRequiredMembers]
    public AsyncSequenceSyntax(SourceLocation location, TypeUseSyntax elementType, bool nullable)
    {
        Location = location;
        ElementType = elementType;
        Nullable = nullable;
    }
}
