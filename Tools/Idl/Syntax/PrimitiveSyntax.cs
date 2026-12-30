// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// A type spelled as a single keyword and carrying no further structure: <c>boolean</c>,
/// <c>byte</c>, <c>octet</c>, <c>bigint</c>, <c>object</c>, <c>symbol</c> or <c>undefined</c>.
/// Wider than the grammar's <c>PrimitiveType</c>, which excludes the last three; they are grouped
/// here because they share the one thing that matters to a consumer — a bare keyword that may be
/// followed by <c>?</c>. <c>any</c> is <see cref="AnySyntax"/>, because it may not.
/// </summary>
internal sealed class PrimitiveSyntax : TypeSyntax
{
    public required PrimitiveKind Kind { get; init; }

    public bool Nullable { get; init; }

    public PrimitiveSyntax()
    {
    }

    [SetsRequiredMembers]
    public PrimitiveSyntax(SourceLocation location, PrimitiveKind kind, bool nullable)
    {
        Location = location;
        Kind = kind;
        Nullable = nullable;
    }
}
