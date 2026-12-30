// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>float</c> or <c>double</c>, optionally <c>unrestricted</c>.</summary>
internal sealed class FloatSyntax : TypeSyntax
{
    public required FloatKind Kind { get; init; }

    public required bool Unrestricted { get; init; }

    public bool Nullable { get; init; }

    public FloatSyntax()
    {
    }

    [SetsRequiredMembers]
    public FloatSyntax(SourceLocation location, FloatKind kind, bool unrestricted, bool nullable)
    {
        Location = location;
        Kind = kind;
        Unrestricted = unrestricted;
        Nullable = nullable;
    }
}
