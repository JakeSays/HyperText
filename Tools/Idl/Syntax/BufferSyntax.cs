// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// One of the buffer source types, such as <c>ArrayBuffer</c> or <c>Uint8Array</c>.
/// </summary>
internal sealed class BufferSyntax : TypeSyntax
{
    public required BufferKind Kind { get; init; }

    public bool Nullable { get; init; }

    public BufferSyntax()
    {
    }

    [SetsRequiredMembers]
    public BufferSyntax(SourceLocation location, BufferKind kind, bool nullable)
    {
        Location = location;
        Kind = kind;
        Nullable = nullable;
    }
}
