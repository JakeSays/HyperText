// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>short</c>, <c>long</c> or <c>long long</c>, optionally <c>unsigned</c>.</summary>
internal sealed class IntegerSyntax : TypeSyntax
{
    public required IntegerKind Kind { get; init; }

    public required bool Unsigned { get; init; }

    public bool Nullable { get; init; }

    public IntegerSyntax()
    {
    }

    [SetsRequiredMembers]
    public IntegerSyntax(SourceLocation location, IntegerKind kind, bool unsigned, bool nullable)
    {
        Location = location;
        Kind = kind;
        Unsigned = unsigned;
        Nullable = nullable;
    }
}
