// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>[Replaceable]</c> — a bare identifier.</summary>
internal sealed class ExtendedAttributeNoArgsSyntax : ExtendedAttributeSyntax
{
    public ExtendedAttributeNoArgsSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeNoArgsSyntax(SourceLocation location, Identifier name)
    {
        Location = location;
        Name = name;
    }
}
