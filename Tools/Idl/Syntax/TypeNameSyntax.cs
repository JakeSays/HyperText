// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// A type written as a bare identifier. What it denotes — an interface, dictionary, enum, callback
/// or typedef — is not known until the whole set of definitions is resolved, so the syntax tree
/// records only the name. Lowering turns it into a semantic type reference.
/// </summary>
internal sealed class TypeNameSyntax : TypeSyntax
{
    public required Identifier Name { get; init; }

    public bool Nullable { get; init; }

    public TypeNameSyntax()
    {
    }

    [SetsRequiredMembers]
    public TypeNameSyntax(SourceLocation location, Identifier name, bool nullable)
    {
        Location = location;
        Name = name;
        Nullable = nullable;
    }
}
