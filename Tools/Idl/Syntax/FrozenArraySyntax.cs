// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>FrozenArray&lt;T&gt;</c>.</summary>
internal sealed class FrozenArraySyntax : TypeSyntax
{
    public required TypeUseSyntax ElementType { get; init; }

    public bool Nullable { get; init; }

    public FrozenArraySyntax()
    {
    }

    [SetsRequiredMembers]
    public FrozenArraySyntax(SourceLocation location, TypeUseSyntax elementType, bool nullable)
    {
        Location = location;
        ElementType = elementType;
        Nullable = nullable;
    }
}
