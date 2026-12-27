// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using Std.Html.Idl.Text;

namespace Std.Html.Idl.Syntax;

/// <summary><c>ByteString</c>, <c>DOMString</c> or <c>USVString</c>.</summary>
internal sealed class StringSyntax : TypeSyntax
{
    public required StringKind Kind { get; init; }

    public bool Nullable { get; init; }

    public StringSyntax()
    {
    }

    [SetsRequiredMembers]
    public StringSyntax(SourceLocation location, StringKind kind, bool nullable)
    {
        Location = location;
        Kind = kind;
        Nullable = nullable;
    }
}
