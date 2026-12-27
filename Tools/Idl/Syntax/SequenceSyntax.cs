// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using Std.Html.Idl.Text;

namespace Std.Html.Idl.Syntax;

/// <summary><c>sequence&lt;T&gt;</c>.</summary>
internal sealed class SequenceSyntax : TypeSyntax
{
    public required TypeUseSyntax ElementType { get; init; }

    public bool Nullable { get; init; }

    public SequenceSyntax()
    {
    }

    [SetsRequiredMembers]
    public SequenceSyntax(SourceLocation location, TypeUseSyntax elementType, bool nullable)
    {
        Location = location;
        ElementType = elementType;
        Nullable = nullable;
    }
}
